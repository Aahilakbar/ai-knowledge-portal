using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;
using Portal.Api.Data;

namespace Portal.Api.Services;

/// <summary>Everything a super administrator can change without a code release (FR-12.01, FR-12.02, FR-12.03, FR-12.05).</summary>
public class PortalSettings
{
    public List<string> Topics { get; set; } = ["General AI Knowledge", "AI Engineering", "AI Ethics", "AI for Business", "Personal Productivity", "AI for Information Technology", "AI for Education", "AI for Healthcare"];
    public List<string> Tags { get; set; } = ["prompting", "certification", "framework", "free", "ethics", "governance", "coding", "machine learning", "business", "education"];
    public List<string> Languages { get; set; } = ["en", "ur", "gu"];
    public int IntermediateFrom { get; set; } = 45;
    public int AdvancedFrom { get; set; } = 78;
    public string AssessmentVersion { get; set; } = "blueprint-1";
    public int ReviewMonths { get; set; } = 12;
    public int ReassessMonths { get; set; } = 3;
    public string PrivacyVersion { get; set; } = "0.1-draft";
    public string PrivacyText { get; set; } = "Draft notice pending formal privacy review (OD-07). We collect your name, email and country to run your account. Outreach contact is separate and optional.";
    public string MailVerify { get; set; } = "Subject: Your AI Knowledge Portal verification code\n\nAssalamu alaikum {name},\nYour verification code is {code}. It expires in 15 minutes.";
    public string MailRequest { get; set; } = "Subject: We received your request {ref}\n\nThank you. A member of the team will reply to you.";

    public string Band(int percent) => percent >= AdvancedFrom ? "adv" : percent >= IntermediateFrom ? "int" : "beg";
}

public class SettingsService(IServiceScopeFactory scopes, IMemoryCache cache)
{
    const string Key = "portal";
    public async Task<PortalSettings> GetAsync() => (await cache.GetOrCreateAsync("settings", async e =>
    {
        e.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
        using var s = scopes.CreateScope();
        var row = await s.ServiceProvider.GetRequiredService<PortalDb>().Settings.AsNoTracking().FirstOrDefaultAsync(x => x.Key == Key);
        return row is null ? new PortalSettings() : JsonSerializer.Deserialize<PortalSettings>(row.Value) ?? new PortalSettings();
    }))!;

    public async Task SaveAsync(PortalDb db, PortalSettings value)
    {
        var json = JsonSerializer.Serialize(value);
        var row = await db.Settings.FirstOrDefaultAsync(x => x.Key == Key);
        if (row is null) db.Settings.Add(new Setting { Key = Key, Value = json }); else row.Value = json;
        await db.SaveChangesAsync();
        cache.Remove("settings");
    }
}

public static class Who
{
    public static int? UserId(this ClaimsPrincipal p) => int.TryParse(p.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    public static string Role(this ClaimsPrincipal p) => p.FindFirstValue(ClaimTypes.Role) ?? "guest";
    public static string Label(this ClaimsPrincipal p) => p.Identity?.IsAuthenticated == true
        ? (p.Role() == Roles.Learner ? "Learner" : $"{p.FindFirstValue(ClaimTypes.Name)} ({p.Role()})") : "Guest";
    public static string StaffName(this ClaimsPrincipal p) => p.FindFirstValue(ClaimTypes.Name) ?? "Staff";
}

public static class AuditExtensions
{
    /// <summary>Queues an audit row on the context; it is written with the caller's SaveChanges so the change and its record commit together.</summary>
    public static void Log(this PortalDb db, ClaimsPrincipal who, string action, string? detail = null, string? entityType = null, int? entityId = null) =>
        db.Audit.Add(new AuditEvent { At = DateTime.UtcNow, ActorId = who.UserId(), Actor = who.Label(), Action = action, Detail = detail?.Length > 600 ? detail[..600] : detail, EntityType = entityType, EntityId = entityId });
}

public class TokenService(IConfiguration cfg)
{
    public const string Cookie = "akp_auth";
    readonly SymmetricSecurityKey _key = new(Encoding.UTF8.GetBytes(cfg["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is not configured")));
    public SymmetricSecurityKey Key => _key;

    public void SignIn(HttpContext ctx, User u)
    {
        var hours = u.Role == Roles.Learner ? 24 * 30 : 8;
        var jwt = new JwtSecurityToken("akp", "akp",
            [new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()), new Claim(ClaimTypes.Role, u.Role), new Claim(ClaimTypes.Name, u.Name)],
            expires: DateTime.UtcNow.AddHours(hours), signingCredentials: new SigningCredentials(_key, SecurityAlgorithms.HmacSha256));
        ctx.Response.Cookies.Append(Cookie, new JwtSecurityTokenHandler().WriteToken(jwt), new CookieOptions
        {
            HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = ctx.Request.IsHttps, Expires = DateTimeOffset.UtcNow.AddHours(hours), Path = "/"
        });
    }

    public void SignOut(HttpContext ctx) => ctx.Response.Cookies.Delete(Cookie, new CookieOptions { Path = "/" });

    public string HashCode(string email, string code) =>
        Convert.ToHexString(HMACSHA256.HashData(_key.Key, Encoding.UTF8.GetBytes(email + ":" + code)));

    public static string NewCode() => RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
}

public interface IEmailSender { Task SendAsync(string to, string template, Dictionary<string, string> values); }

/// <summary>Sends through SMTP when Smtp:Host is configured; otherwise writes the message to the log so development works without a mail provider.</summary>
public class EmailSender(IConfiguration cfg, ILogger<EmailSender> log) : IEmailSender
{
    public async Task SendAsync(string to, string template, Dictionary<string, string> values)
    {
        foreach (var (k, v) in values) template = template.Replace("{" + k + "}", v);
        var subject = "AI Knowledge Portal"; var body = template;
        if (template.StartsWith("Subject:"))
        {
            var nl = template.IndexOf('\n');
            subject = template[8..(nl < 0 ? template.Length : nl)].Trim();
            body = nl < 0 ? "" : template[(nl + 1)..].TrimStart();
        }
        var host = cfg["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host)) { log.LogInformation("Email (not sent, SMTP not configured) to {To}: {Subject}", to, subject); return; }
        try
        {
            using var client = new SmtpClient(host, cfg.GetValue("Smtp:Port", 587)) { EnableSsl = true, Credentials = new NetworkCredential(cfg["Smtp:User"], cfg["Smtp:Password"]) };
            await client.SendMailAsync(new MailMessage(cfg["Smtp:From"] ?? "no-reply@example.org", to, subject, body));
        }
        catch (Exception ex) { log.LogError(ex, "Email delivery failed"); }
    }
}

/// <summary>Usage events are buffered in memory and written in batches so page views never wait on an insert.</summary>
public class EventQueue
{
    readonly Channel<AnalyticsEvent> _ch = Channel.CreateBounded<AnalyticsEvent>(new BoundedChannelOptions(20000) { FullMode = BoundedChannelFullMode.DropOldest });
    public ChannelReader<AnalyticsEvent> Reader => _ch.Reader;
    public void Track(string type, int? resourceId, ClaimsPrincipal who) =>
        _ch.Writer.TryWrite(new AnalyticsEvent { At = DateTime.UtcNow, Type = type, ResourceId = resourceId, Registered = who.Identity?.IsAuthenticated == true });
}

public class EventWriter(EventQueue queue, IServiceScopeFactory scopes, ILogger<EventWriter> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        var batch = new List<AnalyticsEvent>(200);
        while (await queue.Reader.WaitToReadAsync(stop))
        {
            while (batch.Count < 200 && queue.Reader.TryRead(out var e)) batch.Add(e);
            try
            {
                using var s = scopes.CreateScope();
                var db = s.ServiceProvider.GetRequiredService<PortalDb>();
                db.Events.AddRange(batch);
                await db.SaveChangesAsync(stop);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogError(ex, "Dropped {Count} analytics events", batch.Count); }
            batch.Clear();
        }
    }
}
