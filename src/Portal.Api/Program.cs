using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Portal.Api.Data;
using Portal.Api.Endpoints;
using Portal.Api.Services;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

// ---- Data: SQL Server through a pooled context; transient faults are retried ----
builder.Services.AddDbContextPool<PortalDb>(o => o.UseSqlServer(cfg.GetConnectionString("Portal"), sql => sql.EnableRetryOnFailure(5)));

// ---- Services ----
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<SettingsService>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<EventQueue>();
builder.Services.AddHostedService<EventWriter>();
builder.Services.AddSingleton<IEmailSender, EmailSender>();
builder.Services.AddSingleton<AiDrafter>();
builder.Services.AddSingleton<LinkPreview>();
builder.Services.AddHttpClient(LinkPreview.ClientName, c =>
{
    c.Timeout = TimeSpan.FromSeconds(12);
    c.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; LinkPreviewBot/1.0)");
    c.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml");
    c.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
}).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, AutomaticDecompression = System.Net.DecompressionMethods.All, ConnectTimeout = TimeSpan.FromSeconds(6) });
builder.Services.AddHealthChecks().AddDbContextCheck<PortalDb>();
builder.Services.AddOutputCache(o => o.AddPolicy("catalogue", p => p.Expire(TimeSpan.FromSeconds(30)).Tag("catalogue")));
builder.Services.Configure<ForwardedHeadersOptions>(o => { o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto; o.KnownNetworks.Clear(); o.KnownProxies.Clear(); });

// ---- Authentication: signed token in an HttpOnly, SameSite=Strict cookie; the API holds no session state ----
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = "akp", ValidAudience = "akp", ClockSkew = TimeSpan.FromMinutes(1),
        IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(cfg["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is not configured"))),
        NameClaimType = System.Security.Claims.ClaimTypes.Name, RoleClaimType = System.Security.Claims.ClaimTypes.Role,
    };
    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx => { ctx.Token = ctx.Request.Cookies[TokenService.Cookie]; return Task.CompletedTask; },
        // FR-11.01 / UAT-11: every rejected attempt on a restricted function is written to the audit log.
        OnForbidden = ctx => Denied(ctx.HttpContext, "Signed in without the required role"),
        OnChallenge = ctx => ctx.Request.Path.StartsWithSegments("/api/admin") ? Denied(ctx.HttpContext, "Not signed in") : Task.CompletedTask,
    };
});
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("learner", p => p.RequireRole(Roles.Learner))
    .AddPolicy("content", p => p.RequireRole(Roles.Content, Roles.Super))
    .AddPolicy("reports", p => p.RequireRole(Roles.Staff))
    .AddPolicy("super", p => p.RequireRole(Roles.Super));

// ---- Rate limits per client address ----
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    void Window(string name, int permits) => o.AddPolicy(name, ctx => RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromMinutes(1) }));
    Window("auth", 10); Window("write", 60); Window("ai", 12);
});

var app = builder.Build();

app.UseForwardedHeaders();
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff"; h["X-Frame-Options"] = "DENY"; h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Content-Security-Policy"] = "default-src 'self'; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; font-src https://fonts.gstatic.com; img-src 'self' data: https:; frame-ancestors 'none'";
    await next();
});
if (!app.Environment.IsDevelopment()) app.UseHsts();

// The web front end is a separate static app. In production it is served by nginx or a CDN; for a
// single-process local run the API can serve the same folder when Web:Root points at it.
var webRoot = cfg["Web:Root"] is { Length: > 0 } w ? Path.GetFullPath(w, app.Environment.ContentRootPath) : null;
if (webRoot is not null && Directory.Exists(webRoot))
{
    var files = new PhysicalFileProvider(webRoot);
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = files });
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseOutputCache();

app.MapHealthChecks("/healthz");
if (webRoot is not null && Directory.Exists(webRoot))
    app.MapGet("/admin", () => Results.File(Path.Combine(webRoot, "admin", "index.html"), "text/html"));
app.MapPublic();
app.MapAuth();
app.MapAdmin();

// ---- Database: apply migrations and first-run data ----
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PortalDb>();
    if (cfg.GetValue("Database:MigrateOnStartup", true)) await db.Database.MigrateAsync();
    await Seeder.RunAsync(db, cfg, Path.Combine(app.Environment.ContentRootPath, "Seed"), app.Logger);
}

app.Run();

static async Task Denied(HttpContext http, string reason)
{
    var db = http.RequestServices.GetRequiredService<PortalDb>();
    db.Log(http.User, "Access denied", $"{http.Request.Method} {http.Request.Path}: {reason}");
    await db.SaveChangesAsync();
}

public partial class Program;
