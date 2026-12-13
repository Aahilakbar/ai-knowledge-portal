using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Portal.Api.Data;
using Portal.Api.Services;

namespace Portal.Api.Endpoints;

public record ResIn(string? Title, string? Sum, string? Body, string? Url, string? File, string? Fmt, string? Topic, string? Lvl, string? Lang, string? Len, string? Org, string? Owner,
    List<string>? Aud, List<string>? Tags, DateTime? Due, int? Fam, bool Inst, string? Intake, string? Go, string? Board, string? Img, string? ImgUrl);
public record PathIn(string Title, string? Desc, string? Lvl, string? Status, List<int>? Items);
public record GenIn(string? Notes, string? Tstat, bool Visual, int N, string? Diff, List<string>? Types, List<string>? Langs);
public record QTextIn(string? Q, List<string>? Opts, string? Expl, bool Ok);
public record QIn(string? Q, List<string>? Opts, int? Ans, string? Expl, string? Ref, bool Verified, Dictionary<string, QTextIn>? Tr);
public record ManualQuestionIn(string? Type, string? Q, List<string>? Opts, int? Ans, string? Expl, string? Ref);
public record AssessmentQuestionIn(string? Type, string? Domain, int? Ans, Dictionary<string, QTextIn>? Texts);
public record AssessmentIn(string? Version, List<AssessmentQuestionIn>? Questions);
public record StaffIn(string Name, string Email, string Role, string Password);
public record StaffPatch(string? Role, bool? Active);
public record MetaIn(string? Url, string? Text);
public record UrlIn(string? Url);
public record StatusIn(string Status);
public record PublishIn(bool Published);

public static class AdminEndpoints
{
    static readonly string[] UploadTypes = [".pdf", ".pptx", ".ppt", ".docx", ".doc", ".txt", ".mp3", ".mp4", ".png", ".jpg", ".jpeg", ".webp"];
    public static string StoragePath(IConfiguration cfg) => Path.GetFullPath(cfg["Storage:Path"] ?? Path.Combine(AppContext.BaseDirectory, "uploads"));

    static async Task BustAsync(IOutputCacheStore store, IMemoryCache cache) { cache.Remove("home"); await store.EvictByTagAsync("catalogue", default); }

    static object QView(Question q)
    {
        var en = q.Texts.FirstOrDefault(t => t.Language == "en") ?? new QuestionText();
        return new
        {
            id = q.Id, type = q.Type, status = q.Status, weak = q.WeakEvidence, verified = q.Verified, ans = q.CorrectIndex, @ref = q.SourceRef, gen = q.Generator, genAt = q.GeneratedAt, genBy = q.GeneratedBy,
            edited = q.EditedBy, approvedBy = q.ApprovedBy, q = en.Text, opts = en.Options, expl = en.Explanation,
            tr = q.Texts.Where(t => t.Language != "en").ToDictionary(t => t.Language, t => new { q = t.Text, opts = t.Options, expl = t.Explanation, ok = t.Reviewed }),
        };
    }

    static void Apply(Question q, DraftQuestion d, bool weakSource, string generator, string by, List<string> langs)
    {
        var opts = (d.Opts ?? []).Where(o => !string.IsNullOrWhiteSpace(o)).ToList();
        q.Type = d.Type is "mc" or "tf" or "scenario" ? d.Type : "mc";
        q.CorrectIndex = d.Ans is int a && a >= 0 && a < opts.Count ? a : null;
        q.SourceRef = string.IsNullOrWhiteSpace(d.Ref) ? null : d.Ref.Trim()[..Math.Min(d.Ref.Trim().Length, 200)];
        q.WeakEvidence = weakSource || d.Grounded == false;
        q.Verified = false; q.Status = "draft"; q.ApprovedBy = null; q.ApprovedAt = null; q.EditedBy = null;
        q.Generator = generator; q.GeneratedAt = DateTime.UtcNow; q.GeneratedBy = by;
        q.Texts.Clear();
        q.Texts.Add(new QuestionText { Language = "en", Text = d.Q ?? "", Options = opts, Explanation = d.Expl ?? "", Reviewed = true });
        foreach (var l in langs)
            if (d.Tr is not null && d.Tr.TryGetValue(l, out var t) && !string.IsNullOrWhiteSpace(t.Q))
                q.Texts.Add(new QuestionText { Language = l, Text = t.Q!, Options = t.Opts ?? [], Explanation = t.Expl ?? "", Reviewed = false });
    }

    static List<string> OptionLines(List<string>? options) =>
        (options ?? []).Where(o => !string.IsNullOrWhiteSpace(o)).Select(o => o.Trim()).ToList();

    static Task<Quiz?> QuizFor(PortalDb db, int familyId) => db.Quizzes.Include(z => z.Questions).ThenInclude(q => q.Texts)
        .FirstOrDefaultAsync(z => z.Purpose == "content" && z.FamilyId == familyId);

    static Task<TResult> WriteContentQuiz<TResult>(PortalDb db, int familyId, Func<Quiz, TResult> write) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            // Lock the family range when creating a quiz so parallel requests cannot create two quizzes.
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var quiz = await QuizFor(db, familyId);
            if (quiz is null)
            {
                quiz = new Quiz { FamilyId = familyId, Purpose = "content" };
                db.Quizzes.Add(quiz);
            }
            var result = write(quiz);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return result;
        });

    public static void MapAdmin(this WebApplication app)
    {
        var content = app.MapGroup("/api/admin").RequireAuthorization("content");
        var reports = app.MapGroup("/api/admin").RequireAuthorization("reports");
        var super = app.MapGroup("/api/admin").RequireAuthorization("super");

        // ---------- Module 08: content management ----------
        content.MapGet("/summary", async (PortalDb db) =>
        {
            var now = DateTime.UtcNow;
            var byStatus = await db.Resources.GroupBy(r => r.Status).Select(x => new { x.Key, n = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.n);
            var pub = db.Resources.AsNoTracking().Published();
            return new
            {
                total = byStatus.Values.Sum(), published = byStatus.GetValueOrDefault(Status.Published), drafts = byStatus.GetValueOrDefault(Status.Draft) + byStatus.GetValueOrDefault(Status.Review),
                overdue = await db.Resources.CountAsync(r => r.ReviewDueAt < now && r.Status != Status.Archived),
                byAudience = (await pub.Select(r => r.Audiences).ToListAsync()).SelectMany(a => a).GroupBy(a => a).ToDictionary(x => x.Key, x => x.Count()),
                byTopic = await pub.GroupBy(r => r.Topic).Select(x => new { x.Key, n = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.n),
                attention = await db.Resources.AsNoTracking().Where(r => r.Status == Status.Draft || r.Status == Status.Review || (r.ReviewDueAt < now && r.Status != Status.Archived) || (r.PossibleDuplicate && r.Status == Status.Published))
                    .OrderBy(r => r.ReviewDueAt).Take(15).Select(r => new { id = r.Id, title = r.Title, status = r.Status, overdue = r.ReviewDueAt < now, dup = r.PossibleDuplicate }).ToListAsync(),
            };
        });

        content.MapGet("/resources", async (PortalDb db, string? filter, string? q, int page = 1, int pageSize = 100) =>
        {
            var now = DateTime.UtcNow;
            var query = db.Resources.AsNoTracking();
            query = filter switch { "overdue" => query.Where(r => r.ReviewDueAt < now), "dup" => query.Where(r => r.PossibleDuplicate), null or "" => query, _ => query.Where(r => r.Status == filter) };
            if (!string.IsNullOrWhiteSpace(q)) query = query.Where(r => r.Title.Contains(q));
            pageSize = Math.Clamp(pageSize, 1, 200);
            return new
            {
                total = await query.CountAsync(),
                items = await query.OrderByDescending(r => r.UpdatedAt).ThenBy(r => r.Id).Skip((Math.Max(1, page) - 1) * pageSize).Take(pageSize)
                    .Select(r => new { id = r.Id, fam = r.FamilyId, title = r.Title, lang = r.Language, topic = r.Topic, lvl = r.Level, status = r.Status, due = r.ReviewDueAt, overdue = r.ReviewDueAt < now, dup = r.PossibleDuplicate, feat = r.IsFeatured }).ToListAsync(),
            };
        });

        content.MapGet("/resources/{id:int}", async (int id, PortalDb db) =>
        {
            var r = await db.Resources.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (r is null) return Results.NotFound();
            var history = await db.Audit.AsNoTracking().Where(a => a.EntityType == "resource" && a.EntityId == id).OrderByDescending(a => a.At).Take(50).Select(a => new { at = a.At, by = a.Actor, what = a.Action + (a.Detail == null ? "" : ": " + a.Detail) }).ToListAsync();
            return Results.Ok(new { resource = Map.Full(r), history });
        });

        async Task<IResult> SaveResource(int? id, ResIn b, PortalDb db, ClaimsPrincipal who, SettingsService settings, IOutputCacheStore store, IMemoryCache cache)
        {
            var s = await settings.GetAsync();
            var go = Status.All.Contains(b.Go) ? b.Go! : Status.Draft;
            var intake = b.Intake is "upload" or "native" ? b.Intake : "url";
            string T(string? v) => (v ?? "").Trim();
            if (T(b.Title).Length == 0) return Results.BadRequest(new { error = "Give the draft a title." });
            if (go is Status.Published or Status.Review)
            {
                // FR-08.02: mandatory metadata is enforced on the server, not only in the form.
                var miss = new List<string>();
                if (T(b.Sum).Length == 0) miss.Add("summary");
                if (!Catalogue.Formats.Contains(b.Fmt)) miss.Add("format");
                if (!s.Topics.Contains(T(b.Topic))) miss.Add("topic");
                if (!Catalogue.Levels.Contains(b.Lvl)) miss.Add("level");
                if (!s.Languages.Contains(T(b.Lang))) miss.Add("content language");
                if (T(b.Org).Length == 0) miss.Add("source");
                if (b.Aud is not { Count: > 0 }) miss.Add("audience");
                if (b.Due is null) miss.Add("review date");
                if (intake == "url" && !Seeder.ValidUrl(T(b.Url))) miss.Add("a valid https link");
                if (intake == "native" && T(b.Body).Length == 0) miss.Add("content text");
                if (intake == "upload" && T(b.File).Length == 0) miss.Add("an uploaded file");
                if (miss.Count > 0) return Results.BadRequest(new { error = $"Cannot {(go == Status.Published ? "publish" : "send to review")} yet. Missing: {string.Join(", ", miss)}." });
            }
            var isNew = id is null;
            var r = isNew ? new Resource { CreatedAt = DateTime.UtcNow, Status = Status.Draft } : await db.Resources.FirstOrDefaultAsync(x => x.Id == id);
            if (r is null) return Results.NotFound();
            var old = r.Status;
            r.Title = T(b.Title); r.Summary = T(b.Sum); r.Body = T(b.Body).Length > 0 ? T(b.Body) : null;
            r.Url = intake == "url" && T(b.Url).Length > 0 ? T(b.Url) : null; r.FileName = intake == "upload" ? b.File : null;
            r.ImageFile = string.IsNullOrWhiteSpace(b.Img) ? null : Path.GetFileName(b.Img);
            r.ImageUrl = Seeder.ValidUrl(b.ImgUrl) && b.ImgUrl!.Length <= 1000 ? b.ImgUrl.Trim() : null;
            r.Format = T(b.Fmt); r.Topic = T(b.Topic); r.Level = T(b.Lvl); r.Language = T(b.Lang); r.DurationText = T(b.Len).Length > 0 ? T(b.Len) : null; r.DurationBucket = Seeder.DurationBucket(b.Len);
            r.SourceOrg = T(b.Org); r.Owner = T(b.Owner).Length > 0 ? T(b.Owner) : who.StaffName();
            r.Audiences = (b.Aud ?? []).Where(Catalogue.Audiences.Contains).Distinct().ToList(); r.Tags = (b.Tags ?? []).Select(x => x.Trim()).Where(x => x.Length > 0).Distinct().Take(12).ToList();
            r.ReviewDueAt = b.Due; r.IsInstitutional = b.Inst; r.Board = b.Board ?? r.Board ?? "All institutions"; r.Status = go; r.UpdatedAt = DateTime.UtcNow;
            if (go == Status.Published) r.ReviewedAt = DateTime.UtcNow;
            r.Note = r.Url is not null && !Seeder.ValidUrl(r.Url) ? "The link is not a valid web address." : null;
            var urlKey = r.Url?.TrimEnd('/');
            // FR-08.06: flag likely duplicates by link or title; the administrator decides.
            r.PossibleDuplicate = await db.Resources.AnyAsync(x => x.Id != r.Id && x.FamilyId != (b.Fam ?? r.FamilyId) && ((urlKey != null && (x.Url == urlKey || x.Url == urlKey + "/")) || x.Title == r.Title));
            if (isNew) db.Resources.Add(r);
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException) { return Results.Conflict(new { error = "Someone else changed this resource while you were editing. Reload and try again." }); }
            var family = b.Fam is int f && await db.Resources.AnyAsync(x => x.Id == f) ? f : r.Id;
            if (r.FamilyId != family) r.FamilyId = family;
            db.Log(who, isNew ? "Resource created" : old != go ? "Status changed" : "Resource edited", isNew || old == go ? $"{r.Title} [{go}]" : $"{old} → {go}", "resource", r.Id);
            await db.SaveChangesAsync();
            await BustAsync(store, cache);
            return Results.Ok(new { id = r.Id, status = r.Status, dup = r.PossibleDuplicate });
        }
        content.MapPost("/resources", (ResIn b, PortalDb db, ClaimsPrincipal who, SettingsService s, IOutputCacheStore store, IMemoryCache cache) => SaveResource(null, b, db, who, s, store, cache));
        content.MapPut("/resources/{id:int}", (int id, ResIn b, PortalDb db, ClaimsPrincipal who, SettingsService s, IOutputCacheStore store, IMemoryCache cache) => SaveResource(id, b, db, who, s, store, cache));

        content.MapPost("/resources/{id:int}/feature", async (int id, PortalDb db, ClaimsPrincipal who, IOutputCacheStore store, IMemoryCache cache) =>
        {
            var r = await db.Resources.FirstOrDefaultAsync(x => x.Id == id);
            if (r is null) return Results.NotFound();
            r.IsFeatured = !r.IsFeatured;
            db.Log(who, r.IsFeatured ? "Marked featured" : "Removed from featured", r.Title, "resource", id);
            await db.SaveChangesAsync(); await BustAsync(store, cache);
            return Results.Ok(new { feat = r.IsFeatured });
        });

        // Share-preview images (the picture a messaging app shows for a pasted link). Only the address is stored.
        content.MapPost("/preview-image", async (UrlIn b, LinkPreview preview, CancellationToken ct) =>
        {
            var image = await preview.FindImageAsync(b.Url, ct);
            return image is null ? Results.BadRequest(new { error = "That page does not publish a preview image, or it could not be reached." }) : Results.Ok(new { imgUrl = image });
        }).RequireRateLimiting("ai");

        content.MapPost("/resources/fetch-images", async (PortalDb db, LinkPreview preview, ClaimsPrincipal who, IOutputCacheStore store, IMemoryCache cache, CancellationToken ct) =>
        {
            var todo = await db.Resources.Where(r => r.Url != null && r.ImageFile == null && r.ImageUrl == null && r.Status != Status.Archived).OrderBy(r => r.Id).Take(300).ToListAsync(ct);
            var found = 0;
            // A few at a time: quick enough for a catalogue import without hammering any one provider.
            foreach (var batch in todo.Chunk(6))
            {
                var images = await Task.WhenAll(batch.Select(r => preview.FindImageAsync(r.Url, ct)));
                for (var i = 0; i < batch.Length; i++) if (images[i] is not null) { batch[i].ImageUrl = images[i]; found++; }
            }
            db.Log(who, "Preview images fetched", $"{found} found for {todo.Count} resources without an image");
            await db.SaveChangesAsync(ct); await BustAsync(store, cache);
            return Results.Ok(new { checkedCount = todo.Count, found, missing = todo.Where(r => r.ImageUrl == null).Select(r => r.Title) });
        }).RequireRateLimiting("ai");

        content.MapPost("/ai/metadata", async (MetaIn b, AiDrafter ai, SettingsService settings, PortalDb db, ClaimsPrincipal who) =>
        {
            if (string.IsNullOrWhiteSpace(b.Url) && string.IsNullOrWhiteSpace(b.Text)) return Results.BadRequest(new { error = "Add a link or some text first." });
            var (m, generator) = await ai.SuggestMetadataAsync(b.Url ?? "", b.Text ?? "", await settings.GetAsync());
            db.Log(who, "AI metadata suggested", generator); await db.SaveChangesAsync();
            return Results.Ok(new { suggestion = m, generator });
        }).RequireRateLimiting("ai");

        content.MapPost("/uploads", async (IFormFile file, IConfiguration cfg, PortalDb db, ClaimsPrincipal who) =>
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!UploadTypes.Contains(ext)) return Results.BadRequest(new { error = $"That file type is not allowed. Allowed: {string.Join(", ", UploadTypes)}" });
            if (file.Length is 0 or > 50 * 1024 * 1024) return Results.BadRequest(new { error = "Files must be between 1 byte and 50 MB." });
            var dir = StoragePath(cfg); Directory.CreateDirectory(dir);
            // The stored name is generated here; nothing from the client is used as a path.
            var safe = new string(Path.GetFileNameWithoutExtension(file.FileName).Where(c => char.IsLetterOrDigit(c) || c is '-' or ' ').Take(60).ToArray()).Trim();
            var name = $"{Guid.NewGuid():N}_{(safe.Length == 0 ? "file" : safe)}{ext}";
            await using (var fs = File.Create(Path.Combine(dir, name))) await file.CopyToAsync(fs);
            db.Log(who, "File uploaded", name); await db.SaveChangesAsync();
            return Results.Ok(new { file = name });
        }).DisableAntiforgery();

        // ---------- Module 05: curated learning paths ----------
        content.MapGet("/paths", async (PortalDb db) => await db.LearningPaths.AsNoTracking().OrderBy(p => p.Id)
            .Select(p => new { id = p.Id, title = p.Title, desc = p.Description, lvl = p.Level, status = p.Status, items = p.Items.OrderBy(i => i.Position).Select(i => new { id = i.ResourceId, title = db.Resources.Where(r => r.Id == i.ResourceId).Select(r => r.Title).FirstOrDefault() }) }).ToListAsync());

        async Task<IResult> SavePath(int? id, PathIn b, PortalDb db, ClaimsPrincipal who, IOutputCacheStore store, IMemoryCache cache)
        {
            if (string.IsNullOrWhiteSpace(b.Title)) return Results.BadRequest(new { error = "Give the path a title." });
            var items = (b.Items ?? []).Distinct().ToList();
            var valid = await db.Resources.Where(r => items.Contains(r.Id) && r.Status == Status.Published).Select(r => r.Id).ToListAsync();
            items = items.Where(valid.Contains).ToList();
            var status = b.Status == Status.Published ? Status.Published : Status.Draft;
            if (status == Status.Published && items.Count < 2) return Results.BadRequest(new { error = "A published path needs at least two published resources." });
            var p = id is null ? new LearningPath() : await db.LearningPaths.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
            if (p is null) return Results.NotFound();
            p.Title = b.Title.Trim(); p.Description = (b.Desc ?? "").Trim(); p.Level = Catalogue.Levels.Contains(b.Lvl) ? b.Lvl! : "beg"; p.Status = status;
            p.Items.Clear();
            p.Items.AddRange(items.Select((rid, n) => new LearningPathItem { ResourceId = rid, Position = n }));
            if (id is null) db.LearningPaths.Add(p);
            db.Log(who, "Learning path saved", $"{p.Title} [{status}], {items.Count} steps", "path", id);
            await db.SaveChangesAsync(); await BustAsync(store, cache);
            return Results.Ok(new { id = p.Id });
        }
        content.MapPost("/paths", (PathIn b, PortalDb db, ClaimsPrincipal who, IOutputCacheStore store, IMemoryCache cache) => SavePath(null, b, db, who, store, cache));
        content.MapPut("/paths/{id:int}", (int id, PathIn b, PortalDb db, ClaimsPrincipal who, IOutputCacheStore store, IMemoryCache cache) => SavePath(id, b, db, who, store, cache));

        // ---------- Module 09: AI-assisted quiz authoring with human approval ----------
        static IQueryable<Question> ContentQuestions(PortalDb db) =>
            db.Questions.Where(q => db.Quizzes.Any(z => z.Id == q.QuizId && z.Purpose == "content"));

        content.MapGet("/quiz/{resourceId:int}", async (int resourceId, PortalDb db) =>
        {
            var r = await db.Resources.AsNoTracking().FirstOrDefaultAsync(x => x.Id == resourceId);
            if (r is null) return Results.NotFound();
            var z = await QuizFor(db, r.FamilyId);
            return Results.Ok(new { hasBody = !string.IsNullOrWhiteSpace(r.Body), published = z?.Published ?? false, tstat = z?.TranscriptStatus, visual = z?.VisualFlag ?? false, questions = z?.Questions.OrderBy(q => q.Position).ThenBy(q => q.Id).Select(QView) ?? [] });
        });

        content.MapPost("/quiz/{resourceId:int}/questions", async (int resourceId, ManualQuestionIn b, PortalDb db, ClaimsPrincipal who) =>
        {
            var options = OptionLines(b.Opts);
            if (string.IsNullOrWhiteSpace(b.Q) || string.IsNullOrWhiteSpace(b.Expl) || options.Count < 2 || b.Ans is not int answer || answer < 0 || answer >= options.Count)
                return Results.BadRequest(new { error = "Enter a question, at least two options, a valid correct option and an explanation." });
            if (b.Type is not ("mc" or "tf" or "scenario") || b.Type == "tf" && options.Count != 2)
                return Results.BadRequest(new { error = "Choose a valid question type. True / false questions need two options." });
            var resource = await db.Resources.AsNoTracking().FirstOrDefaultAsync(r => r.Id == resourceId && r.Status != Status.Archived);
            if (resource is null) return Results.NotFound();
            var question = await WriteContentQuiz(db, resource.FamilyId, quiz =>
            {
                var item = new Question { Position = quiz.Questions.Select(q => q.Position).DefaultIfEmpty(-1).Max() + 1 };
                Apply(item, new DraftQuestion(b.Type, b.Q.Trim(), options, answer, b.Expl.Trim(), b.Ref, null, null), false, "Manual entry", who.StaffName(), []);
                quiz.Questions.Add(item);
                db.Log(who, "Question added manually", resource.Title, "resource", resource.Id);
                return item;
            });
            return Results.Ok(QView(question));
        });

        content.MapGet("/assessment", async (PortalDb db) =>
        {
            var quiz = await db.Quizzes.AsNoTracking().Include(z => z.Questions).ThenInclude(q => q.Texts)
                .FirstOrDefaultAsync(z => z.Purpose == "assessment" && z.Published);
            if (quiz is null) return Results.NotFound();
            return Results.Ok(new
            {
                version = quiz.Version,
                questions = QuizEngine.Live(quiz).Select(q => new
                {
                    q.Id, q.Type, q.Domain, ans = q.CorrectIndex,
                    texts = q.Texts.ToDictionary(t => t.Language, t => new { q = t.Text, opts = t.Options, expl = t.Explanation })
                })
            });
        });

        content.MapPut("/assessment", async (AssessmentIn b, PortalDb db, ClaimsPrincipal who) =>
        {
            if (b.Questions is not { Count: > 0 }) return Results.BadRequest(new { error = "Add at least one assessment question." });
            var current = await db.Quizzes.SingleOrDefaultAsync(z => z.Purpose == "assessment" && z.Published);
            if (current is null) return Results.NotFound();
            if (current.Version != b.Version) return Results.Conflict(new { error = "The assessment changed. Reload before publishing again." });

            var replacement = new Quiz { Purpose = "assessment", Published = true, Version = $"v-{Guid.NewGuid():N}" };
            var author = who.StaffName();
            var now = DateTime.UtcNow;
            foreach (var (input, position) in b.Questions.Select((item, index) => (item, index)))
            {
                var questionNumber = position + 1;
                if (input is null || input.Type is not ("mc" or "tf" or "scenario") || input.Domain is not ("c" or "p" or "s") || input.Ans is not int answer || input.Texts is null)
                    return Results.BadRequest(new { error = $"Question {questionNumber} needs a type, domain, correct option and translations." });

                var question = new Question
                {
                    Type = input.Type, Domain = input.Domain, Position = position, CorrectIndex = answer,
                    Status = "approved", Verified = true, Generator = "Manual assessment editor",
                    GeneratedAt = now, GeneratedBy = author, ApprovedAt = now, ApprovedBy = author
                };
                foreach (var lang in new[] { "en", "ur", "gu" })
                {
                    input.Texts.TryGetValue(lang, out var translation);
                    var options = OptionLines(translation?.Opts);
                    if (string.IsNullOrWhiteSpace(translation?.Q) || string.IsNullOrWhiteSpace(translation.Expl) ||
                        options.Count < 2 || answer < 0 || answer >= options.Count || input.Type == "tf" && options.Count != 2 ||
                        question.Texts.Count > 0 && options.Count != question.Texts[0].Options.Count)
                        return Results.BadRequest(new { error = $"Question {questionNumber} needs complete English, Urdu and Gujarati versions with the same option count and a valid correct option." });
                    question.Texts.Add(new QuestionText { Language = lang, Text = translation.Q.Trim(), Options = options, Explanation = translation.Expl.Trim(), Reviewed = true });
                }
                replacement.Questions.Add(question);
            }

            current.Published = false;
            db.Quizzes.Add(replacement);
            db.Log(who, "Literacy assessment published", replacement.Version);
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException) { return Results.Conflict(new { error = "The assessment changed. Reload before publishing again." }); }
            return Results.Ok(new { version = replacement.Version });
        });

        content.MapPost("/quiz/{resourceId:int}/generate", async (int resourceId, GenIn b, PortalDb db, AiDrafter ai, ClaimsPrincipal who) =>
        {
            var r = await db.Resources.AsNoTracking().FirstOrDefaultAsync(x => x.Id == resourceId);
            if (r is null) return Results.NotFound();
            var types = (b.Types ?? []).Where(t => t is "mc" or "tf" or "scenario").ToList();
            if (types.Count == 0) return Results.BadRequest(new { error = "Choose at least one question type." });
            var langs = (b.Langs ?? []).Where(l => l is "ur" or "gu").ToList();
            // FR-09.02: record how the text was obtained. "none" means nothing usable, so drafts rest on catalogue details and are flagged.
            var tstat = b.Tstat is "stt" or "none" ? b.Tstat : "text";
            var source = tstat == "none" ? "" : !string.IsNullOrWhiteSpace(b.Notes) ? b.Notes!.Trim() : r.Body ?? "";
            var weak = source.Length == 0;
            var (drafts, generator) = await ai.DraftQuestionsAsync(weak ? $"{r.Title}. {r.Summary}" : source, new QuizSpec(Math.Clamp(b.N, 1, 10), b.Diff ?? "beg", types, langs, weak));
            var validDrafts = drafts.Where(d => !string.IsNullOrWhiteSpace(d.Q) && d.Opts is { Count: >= 2 }).ToList();
            var added = validDrafts.Count;
            if (added == 0) return Results.BadRequest(new { error = "No questions could be drafted from this source. Add more source text." });
            await WriteContentQuiz(db, r.FamilyId, quiz =>
            {
                quiz.TranscriptStatus = tstat;
                quiz.VisualFlag = b.Visual;
                var position = quiz.Questions.Select(q => q.Position).DefaultIfEmpty(-1).Max() + 1;
                foreach (var draft in validDrafts)
                {
                    var item = new Question { Position = position++ };
                    Apply(item, draft, weak, generator, who.StaffName(), langs);
                    quiz.Questions.Add(item);
                }
                db.Log(who, "Quiz draft generated", $"{added} question(s) for {r.Title}; text status: {tstat}; generator: {generator}", "resource", r.Id);
                return added;
            });
            return Results.Ok(new { added, generator });
        }).RequireRateLimiting("ai");

        content.MapPut("/questions/{id:int}", async (int id, QIn b, PortalDb db, ClaimsPrincipal who) =>
        {
            var q = await ContentQuestions(db).Include(x => x.Texts).FirstOrDefaultAsync(x => x.Id == id);
            if (q is null) return Results.NotFound();
            var en = q.Texts.First(t => t.Language == "en");
            var opts = (b.Opts ?? []).Select(o => o.Trim()).Where(o => o.Length > 0).ToList();
            var changed = en.Text != (b.Q ?? "") || !en.Options.SequenceEqual(opts) || en.Explanation != (b.Expl ?? "") || q.CorrectIndex != b.Ans;
            en.Text = b.Q ?? ""; en.Options = opts; en.Explanation = b.Expl ?? "";
            q.CorrectIndex = b.Ans is int a && a >= 0 && a < opts.Count ? a : null; q.SourceRef = string.IsNullOrWhiteSpace(b.Ref) ? null : b.Ref.Trim(); q.Verified = b.Verified;
            foreach (var (lang, t) in b.Tr ?? [])
            {
                var row = q.Texts.FirstOrDefault(x => x.Language == lang);
                if (row is null) continue;
                var tOpts = (t.Opts ?? []).Select(o => o.Trim()).Where(o => o.Length > 0).ToList();
                var tChanged = row.Text != (t.Q ?? "") || !row.Options.SequenceEqual(tOpts) || row.Explanation != (t.Expl ?? "");
                row.Text = t.Q ?? ""; row.Options = tOpts; row.Explanation = t.Expl ?? "";
                // NFR-13: a translation only counts as reviewed if it still lines up with the answer key.
                row.Reviewed = t.Ok && tOpts.Count == opts.Count && !changed;
            }
            if (changed)
            {
                // Any edit to wording or answer sends an approved question back to draft (FR-09.07).
                q.EditedBy = who.StaffName();
                if (q.Status == "approved") { q.Status = "draft"; q.ApprovedBy = null; q.ApprovedAt = null; }
                db.Log(who, "Question edited", en.Text.Length > 80 ? en.Text[..80] : en.Text, "question", q.Id);
            }
            try { await db.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { return Results.Conflict(new { error = "Someone else changed this question. Reload and try again." }); }
            return Results.Ok(QView(q));
        });

        content.MapPost("/questions/{id:int}/approve", async (int id, PortalDb db, ClaimsPrincipal who) =>
        {
            var q = await ContentQuestions(db).Include(x => x.Texts).FirstOrDefaultAsync(x => x.Id == id);
            if (q is null) return Results.NotFound();
            var en = q.Texts.First(t => t.Language == "en");
            if (q.CorrectIndex is null || en.Options.Count < 2 || string.IsNullOrWhiteSpace(en.Explanation) || string.IsNullOrWhiteSpace(en.Text))
                return Results.BadRequest(new { error = "This question needs options, a correct answer and an explanation before approval." });
            if (!q.Verified) return Results.BadRequest(new { error = "Confirm that you checked this question and answer against the source before approving." });
            q.Status = "approved"; q.ApprovedBy = who.StaffName(); q.ApprovedAt = DateTime.UtcNow;
            db.Log(who, "Question approved", en.Text.Length > 80 ? en.Text[..80] : en.Text, "question", q.Id);
            await db.SaveChangesAsync();
            return Results.Ok(QView(q));
        });

        content.MapPost("/questions/{id:int}/unapprove", async (int id, PortalDb db, ClaimsPrincipal who) =>
        {
            var q = await ContentQuestions(db).Include(x => x.Texts).FirstOrDefaultAsync(x => x.Id == id);
            if (q is null) return Results.NotFound();
            q.Status = "draft"; q.ApprovedBy = null; q.ApprovedAt = null;
            db.Log(who, "Approval withdrawn", null, "question", q.Id); await db.SaveChangesAsync();
            return Results.Ok(QView(q));
        });

        content.MapPost("/questions/{id:int}/regenerate", async (int id, GenIn b, PortalDb db, AiDrafter ai, ClaimsPrincipal who) =>
        {
            var q = await ContentQuestions(db).Include(x => x.Texts).FirstOrDefaultAsync(x => x.Id == id);
            var z = q is null ? null : await db.Quizzes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == q.QuizId);
            var r = z?.FamilyId is int f ? await db.Resources.AsNoTracking().FirstOrDefaultAsync(x => x.Id == f) : null;
            if (q is null || r is null) return Results.NotFound();
            var langs = (b.Langs ?? []).Where(l => l is "ur" or "gu").ToList();
            var source = b.Tstat == "none" ? "" : !string.IsNullOrWhiteSpace(b.Notes) ? b.Notes!.Trim() : r.Body ?? "";
            var weak = source.Length == 0;
            var (drafts, generator) = await ai.DraftQuestionsAsync(weak ? $"{r.Title}. {r.Summary}" : source, new QuizSpec(1, b.Diff ?? "beg", [q.Type], langs, weak));
            var d = drafts.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.Q) && x.Opts is { Count: >= 2 });
            if (d is null) return Results.BadRequest(new { error = "Could not draft a replacement from this source." });
            Apply(q, d, weak, generator, who.StaffName(), langs);
            db.Log(who, "Question regenerated", generator, "question", q.Id); await db.SaveChangesAsync();
            return Results.Ok(QView(q));
        }).RequireRateLimiting("ai");

        content.MapDelete("/questions/{id:int}", async (int id, PortalDb db, ClaimsPrincipal who) =>
        {
            var q = await ContentQuestions(db).FirstOrDefaultAsync(x => x.Id == id);
            if (q is null) return Results.NotFound();
            db.Questions.Remove(q); db.Log(who, "Question removed", null, "question", id); await db.SaveChangesAsync();
            return Results.NoContent();
        });

        content.MapPost("/quiz/{resourceId:int}/publish", async (int resourceId, PublishIn b, PortalDb db, ClaimsPrincipal who) =>
        {
            var r = await db.Resources.AsNoTracking().FirstOrDefaultAsync(x => x.Id == resourceId);
            var z = r is null ? null : await QuizFor(db, r.FamilyId);
            if (z is null) return Results.NotFound();
            // FR-09.07: only explicitly approved questions are ever served; a quiz with none cannot go live.
            if (b.Published && !z.Questions.Any(q => q.Status == "approved")) return Results.BadRequest(new { error = "Approve at least one question first." });
            z.Published = b.Published;
            db.Log(who, b.Published ? "Quiz published" : "Quiz unpublished", r!.Title, "resource", r.Id); await db.SaveChangesAsync();
            return Results.Ok(new { published = z.Published });
        });

        content.MapGet("/bank", async (PortalDb db) => await (
            from question in db.Questions.AsNoTracking()
            join quiz in db.Quizzes on question.QuizId equals quiz.Id
            where question.Status == "approved" && (quiz.Purpose == "content" || quiz.Published)
            let resource = db.Resources.Where(r => r.FamilyId == quiz.FamilyId)
                .OrderBy(r => r.Status == Status.Archived).ThenBy(r => r.Id).FirstOrDefault()
            where quiz.Purpose == "assessment" || resource != null
            orderby quiz.Purpose, question.Id
            select new
            {
                question.Id,
                q = question.Texts.Where(t => t.Language == "en").Select(t => t.Text).FirstOrDefault(),
                purpose = quiz.Purpose,
                usedIn = quiz.Purpose == "assessment" ? "AI literacy check (" + quiz.Version + ")" : resource!.Title,
                resourceId = quiz.Purpose == "content" ? (int?)resource!.Id : null,
                languages = question.Texts.Count
            }).Take(500).ToListAsync());

        // ---------- Module 07: institutional requests ----------
        content.MapGet("/requests", async (PortalDb db) => await db.Requests.AsNoTracking().OrderByDescending(r => r.At).Take(200)
            .Select(r => new { id = r.Id, @ref = "REQ-" + r.Id.ToString().PadLeft(5, '0'), at = r.At, org = r.Organisation, purpose = r.Purpose, reply = r.ReplyEmail, status = r.Status }).ToListAsync());

        content.MapPut("/requests/{id:int}", async (int id, StatusIn b, PortalDb db, ClaimsPrincipal who) =>
        {
            var r = await db.Requests.FirstOrDefaultAsync(x => x.Id == id);
            if (r is null || b.Status is not ("New" or "In progress" or "Closed")) return Results.BadRequest();
            r.Status = b.Status; db.Log(who, "Request status changed", $"REQ-{id:D5} → {b.Status}", "request", id); await db.SaveChangesAsync();
            return Results.NoContent();
        });

        // ---------- Module 10: analytics (aggregates only; no individual learner is exposed) ----------
        static async Task<Dictionary<string, object>> Analytics(PortalDb db, SettingsService settings, int days)
        {
            var from = days > 0 ? DateTime.UtcNow.AddDays(-days) : DateTime.MinValue;
            var now = DateTime.UtcNow;
            var s = await settings.GetAsync();
            var ev = db.Events.AsNoTracking().Where(e => e.At >= from);
            var types = await ev.GroupBy(e => e.Type).Select(x => new { x.Key, n = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.n);
            var views = ev.Where(e => e.Type == "view").Join(db.Resources, e => e.ResourceId, r => r.Id, (e, r) => r);
            var learners = db.Users.AsNoTracking().Where(u => u.Role == Roles.Learner);
            var segLists = await learners.Select(u => u.Segments).ToListAsync();
            var segs = segLists.SelectMany(l => l.Count == 0 ? ["Not supplied"] : l).GroupBy(x => x).ToDictionary(x => x.Key, x => x.Count());
            var att = await db.Attempts.AsNoTracking().Where(a => a.Purpose == "assessment").OrderBy(a => a.At).Select(a => new { a.UserId, a.Percent, a.Band, a.At, a.Version }).ToListAsync();
            var perUser = att.GroupBy(a => a.UserId).Select(x => x.ToList()).ToList();
            var both = perUser.Select(attempts => attempts.Where(a => a.Version == attempts[0].Version).ToList()).Where(attempts => attempts.Count > 1).ToList();
            int? Avg(IEnumerable<int> v) { var l = v.ToList(); return l.Count == 0 ? null : (int)Math.Round(l.Average()); }
            var levelCounts = perUser.GroupBy(x => x[^1].Band ?? "?").ToDictionary(x => x.Key, x => x.Count());
            var notAssessed = await learners.CountAsync() - perUser.Count;
            if (notAssessed > 0) levelCounts["Not assessed"] = notAssessed;
            var quiz = db.Attempts.AsNoTracking().Where(a => a.Purpose == "content" && a.At >= from);
            var fb = db.Feedback.AsNoTracking().Where(f => f.At >= from);
            var fbN = await fb.CountAsync();
            return new Dictionary<string, object>
            {
                ["days"] = days,
                ["assessVersion"] = s.AssessmentVersion,
                ["reach"] = new Dictionary<string, int>
                {
                    ["Registered learners"] = await learners.CountAsync(), ["New registrations in period"] = await learners.CountAsync(u => u.CreatedAt >= from),
                    ["Resource views"] = types.GetValueOrDefault("view"), ["Links opened"] = types.GetValueOrDefault("open"), ["Searches"] = types.GetValueOrDefault("search"), ["Marked completed"] = types.GetValueOrDefault("complete"),
                },
                ["guestViews"] = await ev.CountAsync(e => e.Type == "view" && !e.Registered),
                ["byTopic"] = await views.GroupBy(r => r.Topic).Select(x => new { x.Key, n = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.n),
                ["byLanguage"] = await views.GroupBy(r => r.Language).Select(x => new { x.Key, n = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.n),
                ["byLevel"] = await views.GroupBy(r => r.Level).Select(x => new { x.Key, n = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.n),
                ["bySegment"] = segs,
                ["byCountry"] = await learners.GroupBy(u => u.Country ?? "Not supplied").Select(x => new { x.Key, n = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.n),
                ["byLiteracy"] = levelCounts,
                ["literacy"] = new { baselineAvg = Avg(perUser.Select(x => x[0].Percent)), baselineN = perUser.Count, followAvg = Avg(both.Select(x => x[^1].Percent)), followN = both.Count, change = Avg(both.Select(x => x[^1].Percent - x[0].Percent)) },
                ["quiz"] = new { attempts = await quiz.CountAsync(), avg = await quiz.AnyAsync() ? (int?)Math.Round(await quiz.AverageAsync(a => (double)a.Percent)) : null },
                ["feedback"] = new
                {
                    n = fbN, avg = fbN == 0 ? (double?)null : Math.Round(await fb.AverageAsync(f => (double)f.Rating), 1),
                    lowest = await fb.GroupBy(f => f.ResourceId).Select(x => new { id = x.Key, avg = x.Average(f => (double)f.Rating), n = x.Count() }).OrderBy(x => x.avg).Take(5)
                        .Join(db.Resources, x => x.id, r => r.Id, (x, r) => new { title = r.Title, x.avg, x.n }).ToListAsync(),
                },
                ["stale"] = await db.Resources.AsNoTracking().Where(r => r.ReviewDueAt < now && r.Status != Status.Archived).OrderBy(r => r.ReviewDueAt).Take(50).Select(r => new { title = r.Title, due = r.ReviewDueAt }).ToListAsync(),
                ["awaitingReview"] = await db.Resources.CountAsync(r => r.Status == Status.Draft || r.Status == Status.Review),
            };
        }

        reports.MapGet("/analytics", (PortalDb db, SettingsService settings, int days = 0) => Analytics(db, settings, days));

        reports.MapGet("/analytics.csv", async (PortalDb db, SettingsService settings, ClaimsPrincipal who, int days = 0) =>
        {
            var a = await Analytics(db, settings, days);
            var sb = new StringBuilder("section,metric,value,source\n");
            void Rows(string section, object dict, string source) { foreach (var kv in (IEnumerable<KeyValuePair<string, int>>)dict) sb.Append($"\"{section}\",\"{kv.Key.Replace("\"", "\"\"")}\",{kv.Value},\"{source}\"\n"); }
            Rows("Reach", a["reach"], "page events");
            Rows("Views by topic", a["byTopic"], "page events");
            Rows("Views by content language", a["byLanguage"], "page events");
            Rows("Views by content level", a["byLevel"], "page events");
            Rows("Learners by audience segment", a["bySegment"], "learner-supplied");
            Rows("Learners by country", a["byCountry"], "learner-supplied");
            Rows("Learners by literacy level", a["byLiteracy"], "literacy check");
            db.Log(who, "Report exported", days > 0 ? $"Last {days} days" : "All time"); await db.SaveChangesAsync();
            return Results.File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(), "text/csv", "ai-portal-report.csv");
        });

        // ---------- Module 11: staff accounts, deletion requests, audit ----------
        reports.MapGet("/staff", async (PortalDb db) => await db.Users.AsNoTracking().Where(u => u.Role != Roles.Learner).OrderBy(u => u.Id).Select(u => new { id = u.Id, name = u.Name, email = u.Email, role = u.Role, active = u.IsActive }).ToListAsync())
            .RequireAuthorization("super");

        super.MapPost("/staff", async (StaffIn b, PortalDb db, ClaimsPrincipal who) =>
        {
            var email = (b.Email ?? "").Trim().ToLowerInvariant();
            if (!AuthEndpoints.LooksLikeEmail(email) || string.IsNullOrWhiteSpace(b.Name) || !Roles.Staff.Contains(b.Role)) return Results.BadRequest(new { error = "Name, a valid email and a role are required." });
            if ((b.Password ?? "").Length < 12) return Results.BadRequest(new { error = "The password must be at least 12 characters." });
            if (await db.Users.AnyAsync(u => u.Email == email)) return Results.BadRequest(new { error = "An account with that email already exists." });
            var u = new User { Email = email, Name = b.Name.Trim(), Role = b.Role, CreatedAt = DateTime.UtcNow, VerifiedAt = DateTime.UtcNow };
            u.PasswordHash = new PasswordHasher<User>().HashPassword(u, b.Password!);
            db.Users.Add(u); db.Log(who, "Staff account provisioned", $"{u.Name} as {u.Role}"); await db.SaveChangesAsync();
            return Results.Ok(new { id = u.Id });
        });

        super.MapPut("/staff/{id:int}", async (int id, StaffPatch b, PortalDb db, ClaimsPrincipal who) =>
        {
            var u = await db.Users.FirstOrDefaultAsync(x => x.Id == id && x.Role != Roles.Learner);
            if (u is null) return Results.NotFound();
            if (u.Id == who.UserId()) return Results.BadRequest(new { error = "You cannot change your own role or disable yourself." });
            if (b.Role is not null && Roles.Staff.Contains(b.Role) && b.Role != u.Role) { db.Log(who, "Staff role changed", $"{u.Name}: {u.Role} → {b.Role}", "user", id); u.Role = b.Role; }
            if (b.Active is bool act && act != u.IsActive) { u.IsActive = act; db.Log(who, act ? "Staff account enabled" : "Staff account disabled", u.Name, "user", id); }
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        super.MapGet("/deletion-requests", async (PortalDb db) => await db.Users.AsNoTracking().Where(u => u.DeletionRequestedAt != null).OrderBy(u => u.DeletionRequestedAt)
            .Select(u => new { id = u.Id, created = u.CreatedAt, requested = u.DeletionRequestedAt }).ToListAsync());

        super.MapPost("/deletion-requests/{id:int}/process", async (int id, PortalDb db, ClaimsPrincipal who) =>
        {
            var u = await db.Users.FirstOrDefaultAsync(x => x.Id == id && x.Role == Roles.Learner && x.DeletionRequestedAt != null);
            if (u is null) return Results.NotFound();
            await db.LoginCodes.Where(c => c.Email == u.Email).ExecuteDeleteAsync();
            db.Users.Remove(u); // attempts, saved items, progress and consent records cascade
            db.Log(who, "Learner account deleted", "Deletion request processed", "user", id); await db.SaveChangesAsync();
            return Results.NoContent();
        });

        super.MapGet("/audit", async (PortalDb db, int take = 100) => await db.Audit.AsNoTracking().OrderByDescending(a => a.Id).Take(Math.Clamp(take, 1, 500))
            .Select(a => new { at = a.At, who = a.Actor, action = a.Action, detail = a.Detail }).ToListAsync());

        // ---------- Module 12: configuration ----------
        super.MapGet("/settings", (SettingsService settings) => settings.GetAsync());
        super.MapPut("/settings", async (PortalSettings b, SettingsService settings, PortalDb db, ClaimsPrincipal who, IOutputCacheStore store, IMemoryCache cache) =>
        {
            b.Topics = b.Topics.Select(t => t.Trim()).Where(t => t.Length > 0).Distinct().ToList();
            if (b.Topics.Count == 0 || b.IntermediateFrom <= 0 || b.AdvancedFrom <= b.IntermediateFrom || b.AdvancedFrom > 100) return Results.BadRequest(new { error = "Keep at least one topic, and set Intermediate below Advanced (1–100)." });
            b.ReviewMonths = Math.Clamp(b.ReviewMonths, 1, 36); b.ReassessMonths = Math.Clamp(b.ReassessMonths, 1, 24);
            b.Languages = ["en", "ur", "gu"];
            db.Log(who, "Settings changed", $"Thresholds {b.IntermediateFrom}/{b.AdvancedFrom}; review {b.ReviewMonths} months; notice {b.PrivacyVersion}");
            await settings.SaveAsync(db, b); await BustAsync(store, cache);
            return Results.NoContent();
        });
    }
}
