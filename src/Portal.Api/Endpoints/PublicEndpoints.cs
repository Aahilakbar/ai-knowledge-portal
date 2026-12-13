using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Portal.Api.Data;
using Portal.Api.Services;

namespace Portal.Api.Endpoints;

public record ResDto(int Id, int Fam, string Title, string Sum, string? Body, string? Url, string? File, string Fmt, string Topic, List<string> Aud, string Lvl, string? LvT,
    string Lang, string? Len, string? Dur, string? Cost, string? CostT, string? Cert, string? Pre, bool? Priv, string? Eth, string Org, List<string> Tags, string Status,
    bool Feat, bool Inst, string? Board, string? Owner, string? Note, bool Dup, DateTime? Due, DateTime Added, string? Img, string? ImgUrl);
public record CardDto(int Id, string Title, string Org, string Lang, string Lvl, string Fmt, string? Cost, string? Len, string Topic, string? Img, string? ImgUrl);
public record AnswersIn(string? Lang, List<int> Answers, string? Version = null);
public record FeedbackIn(int Rating, string? Comment);
public record RequestIn(string Org, string Purpose, string Reply);

public static class Map
{
    public static ResDto Full(Resource r) => new(r.Id, r.FamilyId, r.Title, r.Summary, r.Body, r.Url, r.FileName, r.Format, r.Topic, r.Audiences, r.Level, r.StatedAudience,
        r.Language, r.DurationText, r.DurationBucket, r.CostType, r.CostText, r.Credential, r.Prerequisites, r.CoversPrivacy, r.EthicsCoverage, r.SourceOrg, r.Tags, r.Status,
        r.IsFeatured, r.IsInstitutional, r.Board, r.Owner, r.Note, r.PossibleDuplicate, r.ReviewDueAt, r.CreatedAt, r.ImageFile, r.ImageUrl);

    public static IQueryable<CardDto> Cards(this IQueryable<Resource> q) =>
        q.Select(r => new CardDto(r.Id, r.Title, r.SourceOrg, r.Language, r.Level, r.Format, r.CostType, r.DurationText, r.Topic, r.ImageFile, r.ImageUrl));

    public static IQueryable<Resource> Published(this IQueryable<Resource> q) => q.Where(r => r.Status == Status.Published);

    public static string Lang(string? l) => l is "ur" or "gu" ? l : "en";
}

public static class QuizEngine
{
    public static List<Question> Live(Quiz quiz) => quiz.Questions.Where(q => q.Status == "approved" && q.CorrectIndex != null).OrderBy(q => q.Position).ThenBy(q => q.Id).ToList();

    /// <summary>Wording in the requested language if a reviewed version exists; otherwise the English original.</summary>
    public static QuestionText Text(Question q, string lang) =>
        q.Texts.FirstOrDefault(t => t.Language == lang && t.Reviewed && t.Options.Count > 0) ?? q.Texts.FirstOrDefault(t => t.Language == "en") ?? q.Texts.First();

    public static object Paper(Quiz quiz, string lang) => Live(quiz).Select(q => { var t = Text(q, lang); return new { id = q.Id, q = t.Text, opts = t.Options, lang = t.Language }; });

    public static (int Score, List<object> Review, Dictionary<string, int[]> Domains) Mark(Quiz quiz, string lang, List<int> answers)
    {
        var live = Live(quiz);
        var review = new List<object>();
        var dom = new Dictionary<string, int[]>();
        var score = 0;
        for (var i = 0; i < live.Count; i++)
        {
            var q = live[i]; var t = Text(q, lang);
            var given = i < answers.Count ? answers[i] : -1;
            var ok = given == q.CorrectIndex;
            if (ok) score++;
            if (q.Domain is not null) { var d = dom.TryGetValue(q.Domain, out var v) ? v : dom[q.Domain] = new int[2]; d[1]++; if (ok) d[0]++; }
            review.Add(new { q = t.Text, correct = ok, answer = t.Options.ElementAtOrDefault(q.CorrectIndex!.Value), expl = t.Explanation });
        }
        return (score, review, dom);
    }
}

public static class PublicEndpoints
{
    public static async Task<List<CardDto>> RecommendAsync(PortalDb db, string? level, List<string> interests, List<string> segments, string lang, HashSet<int> exclude, int take)
    {
        // Candidate set is narrowed in SQL; scoring over a few hundred light rows happens in memory.
        var q = db.Resources.AsNoTracking().Published();
        var li = Array.IndexOf(Catalogue.Levels, level);
        if (li >= 0) { var near = Catalogue.Levels.Where((_, i) => Math.Abs(i - li) <= 1).ToList(); q = q.Where(r => near.Contains(r.Level)); }
        var rows = await q.OrderByDescending(r => r.IsFeatured).ThenBy(r => r.Id).Take(400)
            .Select(r => new { r.Id, r.Title, r.SourceOrg, r.Language, r.Level, r.Format, r.CostType, r.DurationText, r.Topic, r.Audiences, r.IsFeatured, r.ImageFile, r.ImageUrl }).ToListAsync();
        return rows.Where(r => !exclude.Contains(r.Id)).Select(r =>
        {
            double s = 0;
            if (li >= 0) s += r.Level == level ? 3 : 1;
            if (interests.Contains(r.Topic)) s += 2;
            if (segments.Any(r.Audiences.Contains)) s += 1.5;
            if (r.Language == lang) s += 2;
            if (r.IsFeatured) s += .5;
            if (r.CostType == "free") s += .3;
            return (s, r);
        }).OrderByDescending(x => x.s).ThenBy(x => x.r.Id).Take(take)
          .Select(x => new CardDto(x.r.Id, x.r.Title, x.r.SourceOrg, x.r.Language, x.r.Level, x.r.Format, x.r.CostType, x.r.DurationText, x.r.Topic, x.r.ImageFile, x.r.ImageUrl)).ToList();
    }

    public static void MapPublic(this WebApplication app)
    {
        var g = app.MapGroup("/api");

        g.MapGet("/config", async (SettingsService settings, AiDrafter ai) =>
        {
            var s = await settings.GetAsync();
            return new { topics = s.Topics, tags = s.Tags, languages = s.Languages, formats = Catalogue.Formats, audiences = Catalogue.Audiences, levels = Catalogue.Levels,
                thresholds = new[] { s.IntermediateFrom, s.AdvancedFrom }, privacyVersion = s.PrivacyVersion, privacyText = s.PrivacyText, reassessMonths = s.ReassessMonths, aiModel = ai.ModelAvailable };
        });

        g.MapGet("/home", async (PortalDb db, IMemoryCache cache) => await cache.GetOrCreateAsync("home", async e =>
        {
            e.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60);
            var pub = db.Resources.AsNoTracking().Published();
            var aud = (await pub.Select(r => r.Audiences).ToListAsync()).SelectMany(a => a).GroupBy(a => a).ToDictionary(x => x.Key, x => x.Count());
            return new
            {
                featured = await pub.Where(r => r.IsFeatured).OrderBy(r => r.Id).Take(6).Cards().ToListAsync(),
                recent = await pub.OrderByDescending(r => r.CreatedAt).Take(6).Cards().ToListAsync(),
                audiences = aud,
            };
        }));

        g.MapGet("/resources", async (PortalDb db, EventQueue events, ClaimsPrincipal user, string? q, string? topic, string? aud, string? level, string? lang, string? format,
            string? dur, string? cost, bool? inst, string? board, string? pref, int page = 1, int pageSize = 24) =>
        {
            var query = db.Resources.AsNoTracking().Published();
            if (!string.IsNullOrWhiteSpace(q)) { var s = q.Trim(); query = query.Where(r => r.Title.Contains(s) || r.Summary.Contains(s) || r.SourceOrg.Contains(s) || r.Tags.Contains(s)); events.Track("search", null, user); }
            if (!string.IsNullOrEmpty(topic)) query = query.Where(r => r.Topic == topic);
            if (!string.IsNullOrEmpty(aud)) query = query.Where(r => r.Audiences.Contains(aud));
            if (!string.IsNullOrEmpty(level)) query = query.Where(r => r.Level == level);
            if (!string.IsNullOrEmpty(lang)) query = query.Where(r => r.Language == lang);
            if (!string.IsNullOrEmpty(format)) query = query.Where(r => r.Format == format);
            if (!string.IsNullOrEmpty(dur)) query = query.Where(r => r.DurationBucket == dur);
            if (!string.IsNullOrEmpty(cost)) query = query.Where(r => r.CostType == cost);
            if (inst == true) query = query.Where(r => r.IsInstitutional);
            if (!string.IsNullOrEmpty(board)) query = query.Where(r => r.Board == board);
            pageSize = Math.Clamp(pageSize, 1, 60); page = Math.Max(1, page);
            var p = Map.Lang(pref);
            var total = await query.CountAsync();
            var items = await query.OrderByDescending(r => r.Language == p).ThenByDescending(r => r.IsFeatured).ThenBy(r => r.Title)
                .Skip((page - 1) * pageSize).Take(pageSize).Cards().ToListAsync();
            return new { total, page, pageSize, items, prefAvailable = p == "en" || await query.AnyAsync(r => r.Language == p) };
        }).CacheOutput("catalogue");

        g.MapGet("/boards", async (PortalDb db) => await db.Resources.AsNoTracking().Published().Where(r => r.IsInstitutional && r.Board != null).Select(r => r.Board!).Distinct().ToListAsync()).CacheOutput("catalogue");

        g.MapGet("/resources/{id:int}", async (int id, PortalDb db, ClaimsPrincipal user, EventQueue events) =>
        {
            var r = await db.Resources.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            var staff = Roles.Staff.Contains(user.Role());
            if (r is null || (r.Status != Status.Published && !staff)) return Results.NotFound();
            var variants = await db.Resources.AsNoTracking().Where(x => x.FamilyId == r.FamilyId && x.Status == Status.Published).Select(x => new { id = x.Id, lang = x.Language, fmt = x.Format }).ToListAsync();
            var hasQuiz = await db.Quizzes.AnyAsync(z => z.Purpose == "content" && z.FamilyId == r.FamilyId && z.Published && z.Questions.Any(q => q.Status == "approved"));
            bool saved = false; string? progress = null;
            if (user.UserId() is int uid)
            {
                saved = await db.SavedResources.AnyAsync(s => s.UserId == uid && s.ResourceId == id);
                progress = await db.ProgressRecords.Where(p => p.UserId == uid && p.ResourceId == id).Select(p => p.Status).FirstOrDefaultAsync();
            }
            events.Track("view", id, user);
            return Results.Ok(new { resource = Map.Full(r), variants, hasQuiz, saved, progress });
        });

        g.MapPost("/resources/{id:int}/open", (int id, ClaimsPrincipal user, EventQueue events) => { events.Track("open", id, user); return Results.NoContent(); });

        g.MapPost("/resources/{id:int}/feedback", async (int id, FeedbackIn body, PortalDb db, ClaimsPrincipal user, EventQueue events) =>
        {
            if (body.Rating is < 1 or > 5) return Results.BadRequest(new { error = "Rating must be between 1 and 5." });
            if (!await db.Resources.AnyAsync(r => r.Id == id && r.Status == Status.Published)) return Results.NotFound();
            // Feedback is stored without a user id so comments cannot be traced to a learner.
            db.Feedback.Add(new ContentFeedback { ResourceId = id, Rating = body.Rating, Comment = body.Comment?.Trim() is { Length: > 0 } c ? (c.Length > 500 ? c[..500] : c) : null, At = DateTime.UtcNow });
            await db.SaveChangesAsync();
            events.Track("feedback", id, user);
            return Results.NoContent();
        }).RequireRateLimiting("write");

        g.MapGet("/paths", async (PortalDb db) => await db.LearningPaths.AsNoTracking().Where(p => p.Status == Status.Published)
            .Select(p => new { id = p.Id, title = p.Title, desc = p.Description, lvl = p.Level, items = p.Items.OrderBy(i => i.Position).Select(i => i.ResourceId) }).ToListAsync()).CacheOutput("catalogue");

        g.MapGet("/paths/{id:int}", async (int id, PortalDb db) =>
        {
            var p = await db.LearningPaths.AsNoTracking().Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id && x.Status == Status.Published);
            if (p is null) return Results.NotFound();
            var ids = p.Items.OrderBy(i => i.Position).Select(i => i.ResourceId).ToList();
            var cards = await db.Resources.AsNoTracking().Published().Where(r => ids.Contains(r.Id)).Cards().ToListAsync();
            return Results.Ok(new { id = p.Id, title = p.Title, desc = p.Description, lvl = p.Level, items = ids.Select(i => cards.FirstOrDefault(c => c.Id == i)).Where(c => c != null) });
        }).CacheOutput("catalogue");

        // ---- Literacy assessment (standardised blueprint; reported separately from content quizzes) ----
        g.MapGet("/assessment", async (string? lang, PortalDb db) =>
        {
            var quiz = await db.Quizzes.AsNoTracking().Include(z => z.Questions).ThenInclude(q => q.Texts).FirstOrDefaultAsync(z => z.Purpose == "assessment" && z.Published);
            return quiz is null ? Results.NotFound() : Results.Ok(new { version = quiz.Version, questions = QuizEngine.Paper(quiz, Map.Lang(lang)) });
        });

        g.MapPost("/assessment/submit", async (AnswersIn body, PortalDb db, ClaimsPrincipal user, SettingsService settings, EventQueue events) =>
        {
            var quiz = await db.Quizzes.Include(z => z.Questions).ThenInclude(q => q.Texts)
                .FirstOrDefaultAsync(z => z.Purpose == "assessment" && (body.Version == null ? z.Published : z.Version == body.Version));
            if (quiz is null) return Results.NotFound(new { error = "That assessment version is unavailable. Start the literacy check again." });
            var s = await settings.GetAsync();
            var lang = Map.Lang(body.Lang);
            var (score, review, dom) = QuizEngine.Mark(quiz, lang, body.Answers ?? []);
            var total = review.Count;
            var pct = total == 0 ? 0 : (int)Math.Round(score * 100.0 / total);
            var band = s.Band(pct);
            var interests = new List<string>(); var segments = new List<string>(); var done = new HashSet<int>();
            var stored = false;
            if (user.UserId() is int uid && user.Role() == Roles.Learner)
            {
                db.Attempts.Add(new Attempt { UserId = uid, QuizId = quiz.Id, Purpose = "assessment", Score = score, Total = total, Percent = pct, Band = band, DomainJson = JsonSerializer.Serialize(dom), Language = lang, Version = quiz.Version, At = DateTime.UtcNow });
                await db.SaveChangesAsync();
                stored = true;
                var u = await db.Users.AsNoTracking().FirstAsync(x => x.Id == uid);
                interests = u.Interests; segments = u.Segments;
                done = (await db.ProgressRecords.Where(p => p.UserId == uid && p.Status == "done").Select(p => p.ResourceId).ToListAsync()).ToHashSet();
            }
            events.Track("assess", null, user);
            return Results.Ok(new { score, total, pct, band, dom, review, stored, thresholds = new[] { s.IntermediateFrom, s.AdvancedFrom }, recs = await RecommendAsync(db, band, interests, segments, lang, done, 4) });
        }).RequireRateLimiting("write");

        // ---- Content quizzes ----
        g.MapGet("/resources/{id:int}/quiz", async (int id, string? lang, PortalDb db) =>
        {
            var quiz = await FindQuizAsync(db, id);
            return quiz is null ? Results.NotFound() : Results.Ok(new { questions = QuizEngine.Paper(quiz, Map.Lang(lang)) });
        });

        g.MapPost("/resources/{id:int}/quiz/submit", async (int id, AnswersIn body, PortalDb db, ClaimsPrincipal user, EventQueue events) =>
        {
            var quiz = await FindQuizAsync(db, id);
            if (quiz is null) return Results.NotFound();
            var (score, review, _) = QuizEngine.Mark(quiz, Map.Lang(body.Lang), body.Answers ?? []);
            if (user.UserId() is int uid && user.Role() == Roles.Learner)
            {
                db.Attempts.Add(new Attempt { UserId = uid, QuizId = quiz.Id, Purpose = "content", ResourceId = id, Score = score, Total = review.Count, Percent = review.Count == 0 ? 0 : (int)Math.Round(score * 100.0 / review.Count), Language = Map.Lang(body.Lang), At = DateTime.UtcNow });
                await db.SaveChangesAsync();
            }
            events.Track("quiz", id, user);
            return Results.Ok(new { score, total = review.Count, review });
        }).RequireRateLimiting("write");

        g.MapGet("/recommendations", async (string? level, string? lang, PortalDb db, ClaimsPrincipal user) =>
        {
            var interests = new List<string>(); var segments = new List<string>(); var done = new HashSet<int>();
            if (user.UserId() is int uid)
            {
                var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == uid);
                if (u is not null)
                {
                    interests = u.Interests; segments = u.Segments;
                    level ??= await db.Attempts.Where(a => a.UserId == uid && a.Purpose == "assessment").OrderByDescending(a => a.At).Select(a => a.Band).FirstOrDefaultAsync() ?? u.SelfLevel;
                    done = (await db.ProgressRecords.Where(p => p.UserId == uid && p.Status == "done").Select(p => p.ResourceId).ToListAsync()).ToHashSet();
                }
            }
            return await RecommendAsync(db, level, interests, segments, Map.Lang(lang), done, 6);
        });

        g.MapPost("/requests", async (RequestIn body, PortalDb db, SettingsService settings, IEmailSender mail) =>
        {
            if (string.IsNullOrWhiteSpace(body.Org) || string.IsNullOrWhiteSpace(body.Purpose) || !AuthEndpoints.LooksLikeEmail(body.Reply))
                return Results.BadRequest(new { error = "Organisation, request and a valid reply email are required." });
            var s = await settings.GetAsync();
            var req = new InstitutionalRequest { Organisation = body.Org.Trim(), Purpose = body.Purpose.Trim(), ReplyEmail = body.Reply.Trim(), NoticeVersion = s.PrivacyVersion, At = DateTime.UtcNow };
            db.Requests.Add(req);
            await db.SaveChangesAsync();
            var reference = $"REQ-{req.Id:D5}";
            await mail.SendAsync(req.ReplyEmail, s.MailRequest, new() { ["ref"] = reference });
            return Results.Ok(new { reference });
        }).RequireRateLimiting("auth");

        g.MapGet("/files/{name}", (string name, IConfiguration cfg) =>
        {
            if (name != Path.GetFileName(name)) return Results.NotFound();
            var path = Path.Combine(AdminEndpoints.StoragePath(cfg), name);
            if (!File.Exists(path)) return Results.NotFound();
            // Images are shown inline as thumbnails; everything else is offered as a download.
            var image = Path.GetExtension(name).ToLowerInvariant() switch { ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg", ".webp" => "image/webp", _ => null };
            return image is not null ? Results.File(path, image) : Results.File(path, "application/octet-stream", name[(name.IndexOf('_') + 1)..]);
        });
    }

    static Task<Quiz?> FindQuizAsync(PortalDb db, int resourceId) => db.Quizzes.Include(z => z.Questions).ThenInclude(q => q.Texts)
        .FirstOrDefaultAsync(z => z.Purpose == "content" && z.Published && db.Resources.Any(r => r.Id == resourceId && r.FamilyId == z.FamilyId && r.Status == Status.Published));
}
