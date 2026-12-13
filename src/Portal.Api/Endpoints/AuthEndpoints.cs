using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Portal.Api.Data;
using Portal.Api.Services;

namespace Portal.Api.Endpoints;

public record RegisterIn(string Name, string Email, string? Country, bool Consent);
public record EmailIn(string Email);
public record VerifyIn(string Email, string Code);
public record StaffLoginIn(string Email, string Password);
public record ProfileIn(string Name, string? Country, string? Age, string? Bg, List<string>? Segments, List<string>? Interests, string? Level, string? Lang, bool Consent);
public record ProgressIn(string? Status);

public static class AuthEndpoints
{
    public static bool LooksLikeEmail(string? s) => s is not null && s.Length <= 254 && Regex.IsMatch(s.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    static async Task<object> IssueCodeAsync(PortalDb db, TokenService tokens, IEmailSender mail, SettingsService settings, IHostEnvironment env, IConfiguration cfg, string email, string? name, string? country, bool consent)
    {
        var code = TokenService.NewCode();
        db.LoginCodes.Add(new LoginCode { Email = email, CodeHash = tokens.HashCode(email, code), ExpiresAt = DateTime.UtcNow.AddMinutes(15), Name = name, Country = country, Consent = consent });
        await db.SaveChangesAsync();
        var s = await settings.GetAsync();
        await mail.SendAsync(email, s.MailVerify, new() { ["name"] = name ?? "", ["code"] = code });
        // Without a mail provider the code can be echoed back so the flow is testable: always in Development, and on a
        // test server only when Auth:ShowCodeOnScreen is switched on. Never enable that for real users: it removes email verification.
        var expose = string.IsNullOrWhiteSpace(cfg["Smtp:Host"]) && (env.IsDevelopment() || cfg.GetValue("Auth:ShowCodeOnScreen", false));
        return new { sent = true, devCode = expose ? code : null };
    }

    static object Profile(User u, DateTime? consentAt, string? consentVer) => new
    {
        id = u.Id, name = u.Name, email = u.Email, role = u.Role, country = u.Country, age = u.AgeGroup, bg = u.Background, lang = u.Language, level = u.SelfLevel,
        segments = u.Segments, interests = u.Interests, consent = new { on = u.OutreachConsent, at = consentAt, ver = consentVer }, delReq = u.DeletionRequestedAt, created = u.CreatedAt,
    };

    public static void MapAuth(this WebApplication app)
    {
        var g = app.MapGroup("/api");

        g.MapPost("/auth/register", async (RegisterIn body, PortalDb db, TokenService tokens, IEmailSender mail, SettingsService settings, IHostEnvironment env, IConfiguration cfg) =>
        {
            if (string.IsNullOrWhiteSpace(body.Name) || body.Name.Length > 120 || !LooksLikeEmail(body.Email)) return Results.BadRequest(new { error = "A name and a valid email address are required." });
            return Results.Ok(await IssueCodeAsync(db, tokens, mail, settings, env, cfg, body.Email.Trim().ToLowerInvariant(), body.Name.Trim(), body.Country, body.Consent));
        }).RequireRateLimiting("auth");

        g.MapPost("/auth/login", async (EmailIn body, PortalDb db, TokenService tokens, IEmailSender mail, SettingsService settings, IHostEnvironment env, IConfiguration cfg) =>
        {
            if (!LooksLikeEmail(body.Email)) return Results.BadRequest(new { error = "Enter a valid email address." });
            var email = body.Email.Trim().ToLowerInvariant();
            // The reply is the same whether or not an account exists, so the endpoint cannot be used to discover who has registered.
            if (!await db.Users.AnyAsync(u => u.Email == email && u.Role == Roles.Learner && u.IsActive)) return Results.Ok(new { sent = true, devCode = (string?)null });
            return Results.Ok(await IssueCodeAsync(db, tokens, mail, settings, env, cfg, email, null, null, false));
        }).RequireRateLimiting("auth");

        g.MapPost("/auth/verify", async (VerifyIn body, HttpContext ctx, PortalDb db, TokenService tokens, SettingsService settings, EventQueue events) =>
        {
            var email = (body.Email ?? "").Trim().ToLowerInvariant();
            var row = await db.LoginCodes.Where(c => c.Email == email && !c.Used && c.ExpiresAt > DateTime.UtcNow).OrderByDescending(c => c.Id).FirstOrDefaultAsync();
            if (row is null || row.Attempts >= 5) return Results.BadRequest(new { error = "That code has expired. Request a new one." });
            row.Attempts++;
            if (row.CodeHash != tokens.HashCode(email, (body.Code ?? "").Trim())) { await db.SaveChangesAsync(); return Results.BadRequest(new { error = "That code does not match." }); }
            row.Used = true;
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user is null)
            {
                if (row.Name is null) { await db.SaveChangesAsync(); return Results.BadRequest(new { error = "That code does not match." }); }
                var s = await settings.GetAsync();
                user = new User { Email = email, Name = row.Name, Country = row.Country, Role = Roles.Learner, OutreachConsent = row.Consent, CreatedAt = DateTime.UtcNow, VerifiedAt = DateTime.UtcNow };
                db.Users.Add(user);
                await db.SaveChangesAsync();
                db.ConsentRecords.Add(new ConsentRecord { UserId = user.Id, Granted = row.Consent, NoticeVersion = s.PrivacyVersion, At = DateTime.UtcNow });
                events.Track("register", null, ctx.User);
            }
            else if (user.Role != Roles.Learner || !user.IsActive) { await db.SaveChangesAsync(); return Results.BadRequest(new { error = "That code does not match." }); }
            await db.SaveChangesAsync();
            tokens.SignIn(ctx, user);
            return Results.Ok(new { ok = true });
        }).RequireRateLimiting("auth");

        g.MapPost("/auth/staff-login", async (StaffLoginIn body, HttpContext ctx, PortalDb db, TokenService tokens) =>
        {
            var email = (body.Email ?? "").Trim().ToLowerInvariant();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email && u.Role != Roles.Learner);
            var ok = user is { IsActive: true, PasswordHash: not null } &&
                     new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, body.Password ?? "") != PasswordVerificationResult.Failed;
            if (!ok)
            {
                db.Audit.Add(new AuditEvent { At = DateTime.UtcNow, Actor = "Unknown", Action = "Staff sign-in failed", Detail = "Wrong email or password, or the account is disabled" });
                await db.SaveChangesAsync();
                return Results.BadRequest(new { error = "Wrong email or password." });
            }
            db.Audit.Add(new AuditEvent { At = DateTime.UtcNow, ActorId = user!.Id, Actor = $"{user.Name} ({user.Role})", Action = "Staff sign-in" });
            await db.SaveChangesAsync();
            tokens.SignIn(ctx, user);
            return Results.Ok(new { ok = true, role = user.Role });
        }).RequireRateLimiting("auth");

        g.MapPost("/auth/logout", (HttpContext ctx, TokenService tokens) => { tokens.SignOut(ctx); return Results.NoContent(); });

        g.MapGet("/me", async (ClaimsPrincipal who, HttpContext ctx, PortalDb db, TokenService tokens) =>
        {
            if (who.UserId() is not int uid) return Results.Ok(new { guest = true });
            var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == uid && x.IsActive);
            if (u is null) { tokens.SignOut(ctx); return Results.Ok(new { guest = true }); }
            var c = await db.ConsentRecords.Where(x => x.UserId == uid).OrderByDescending(x => x.Id).FirstOrDefaultAsync();
            return Results.Ok(Profile(u, c?.At, c?.NoticeVersion));
        });

        // ---- Learner self-service (FR-02.06, FR-05.02, FR-05.04, FR-11.05) ----
        var me = g.MapGroup("/me").RequireAuthorization("learner");

        me.MapPut("", async (ProfileIn body, ClaimsPrincipal who, PortalDb db, SettingsService settings) =>
        {
            var u = await db.Users.FirstAsync(x => x.Id == who.UserId());
            var s = await settings.GetAsync();
            if (!string.IsNullOrWhiteSpace(body.Name)) u.Name = body.Name.Trim()[..Math.Min(body.Name.Trim().Length, 120)];
            u.Country = body.Country; u.AgeGroup = N(body.Age); u.Background = N(body.Bg);
            u.Segments = (body.Segments ?? []).Where(Catalogue.Audiences.Contains).Distinct().ToList();
            u.Interests = (body.Interests ?? []).Where(s.Topics.Contains).Distinct().ToList();
            u.SelfLevel = Catalogue.Levels.Contains(body.Level) ? body.Level : null;
            u.Language = Map.Lang(body.Lang);
            if (body.Consent != u.OutreachConsent)
            {
                u.OutreachConsent = body.Consent;
                db.ConsentRecords.Add(new ConsentRecord { UserId = u.Id, Granted = body.Consent, NoticeVersion = s.PrivacyVersion, At = DateTime.UtcNow });
            }
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        me.MapPost("/deletion-request", async (ClaimsPrincipal who, PortalDb db) =>
        {
            var u = await db.Users.FirstAsync(x => x.Id == who.UserId());
            u.DeletionRequestedAt ??= DateTime.UtcNow;
            db.Log(who, "Deletion requested", "Learner asked for their data to be deleted", "user", u.Id);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        me.MapGet("/dashboard", async (string? lang, ClaimsPrincipal who, PortalDb db) =>
        {
            var uid = who.UserId()!.Value;
            var u = await db.Users.AsNoTracking().FirstAsync(x => x.Id == uid);
            var attempts = await db.Attempts.AsNoTracking().Where(a => a.UserId == uid).OrderBy(a => a.At)
                .Select(a => new { a.Purpose, a.At, a.Score, a.Total, a.Percent, a.Band, a.ResourceId, title = db.Resources.Where(r => r.Id == a.ResourceId).Select(r => r.Title).FirstOrDefault() }).ToListAsync();
            var progress = await db.ProgressRecords.AsNoTracking().Where(p => p.UserId == uid)
                .Join(db.Resources, p => p.ResourceId, r => r.Id, (p, r) => new { id = r.Id, title = r.Title, status = p.Status }).ToListAsync();
            var saved = await db.SavedResources.AsNoTracking().Where(s => s.UserId == uid).OrderByDescending(s => s.At)
                .Join(db.Resources.Published(), s => s.ResourceId, r => r.Id, (s, r) => r).Cards().ToListAsync();
            var level = attempts.LastOrDefault(a => a.Purpose == "assessment")?.Band ?? u.SelfLevel;
            var done = progress.Where(p => p.status == "done").Select(p => p.id).ToHashSet();
            return new
            {
                level, saved, progress,
                assessments = attempts.Where(a => a.Purpose == "assessment").Select(a => new { at = a.At, pct = a.Percent, band = a.Band, score = a.Score, total = a.Total }),
                quizzes = attempts.Where(a => a.Purpose == "content").Select(a => new { at = a.At, score = a.Score, total = a.Total, title = a.title }),
                recs = await PublicEndpoints.RecommendAsync(db, level, u.Interests, u.Segments, Map.Lang(lang ?? u.Language), done, 6),
            };
        });

        me.MapPut("/saved/{id:int}", async (int id, ClaimsPrincipal who, PortalDb db) =>
        {
            var uid = who.UserId()!.Value;
            if (!await db.Resources.AnyAsync(r => r.Id == id)) return Results.NotFound();
            if (!await db.SavedResources.AnyAsync(s => s.UserId == uid && s.ResourceId == id)) { db.SavedResources.Add(new SavedResource { UserId = uid, ResourceId = id, At = DateTime.UtcNow }); await db.SaveChangesAsync(); }
            return Results.NoContent();
        });

        me.MapDelete("/saved/{id:int}", async (int id, ClaimsPrincipal who, PortalDb db) =>
        {
            await db.SavedResources.Where(s => s.UserId == who.UserId() && s.ResourceId == id).ExecuteDeleteAsync();
            return Results.NoContent();
        });

        me.MapPut("/progress/{id:int}", async (int id, ProgressIn body, ClaimsPrincipal who, PortalDb db, EventQueue events) =>
        {
            var uid = who.UserId()!.Value;
            var row = await db.ProgressRecords.FirstOrDefaultAsync(p => p.UserId == uid && p.ResourceId == id);
            if (body.Status is not ("ip" or "done")) { if (row is not null) db.ProgressRecords.Remove(row); }
            else if (row is null)
            {
                if (!await db.Resources.AnyAsync(r => r.Id == id)) return Results.NotFound();
                db.ProgressRecords.Add(new ProgressRecord { UserId = uid, ResourceId = id, Status = body.Status, UpdatedAt = DateTime.UtcNow });
            }
            else { row.Status = body.Status; row.UpdatedAt = DateTime.UtcNow; }
            await db.SaveChangesAsync();
            if (body.Status == "done") events.Track("complete", id, who);
            return Results.NoContent();
        });
    }

    static string? N(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
