using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Portal.Api.Data;

/// <summary>First-run data: the recommended-learning catalogue, starter learning paths, the literacy blueprint and the first staff accounts.</summary>
public static class Seeder
{
    static readonly Dictionary<char, string> Sub = new()
    {
        ['G'] = "General AI Knowledge", ['E'] = "AI Engineering", ['X'] = "AI Ethics", ['B'] = "AI for Business",
        ['P'] = "Personal Productivity", ['I'] = "AI for Information Technology", ['D'] = "AI for Education", ['H'] = "AI for Healthcare",
    };

    public static string? DurationBucket(string? len)
    {
        if (string.IsNullOrWhiteSpace(len)) return null;
        bool M(string p) => Regex.IsMatch(len, p, RegexOptions.IgnoreCase);
        if (M("month")) return "long";
        if (M("hour|short|minute") && !M("week|month")) return "short";
        if (M("week|day|courses") && !M("self-paced$")) return "medium";
        return "self";
    }

    public static bool ValidUrl(string? url) => url is not null && Regex.IsMatch(url, @"^https://[^/\s]+\.[^/\s]+");

    public static async Task RunAsync(PortalDb db, IConfiguration cfg, string seedDir, ILogger log)
    {
        await SeedStaffAsync(db, cfg, log);
        if (await db.Resources.AnyAsync()) return;

        var now = DateTime.UtcNow;
        var due = now.AddMonths(12);
        var seen = new HashSet<string>();
        var list = new List<Resource>();
        var lines = (await File.ReadAllLinesAsync(Path.Combine(seedDir, "catalogue.txt"))).Where(l => l.Contains('|')).ToList();
        for (var i = 0; i < lines.Count; i++)
        {
            var f = lines[i].Split('|');
            string code = f[0], title = f[1], org = f[2], lv = f[3], cert = f[4], len = f[5], cost = f[6], pre = f[7], pe = f[8], url = f[9].Trim();
            var sub = code[1];
            bool Lv(string p) => Regex.IsMatch(lv, p, RegexOptions.IgnoreCase);
            var level = Lv("advanced|graduate") ? "adv" : Lv("intermediate|associate|developer|data scientist|professional level") || Regex.IsMatch(pre, "python|ML|programming", RegexOptions.IgnoreCase) ? "int" : "beg";
            var aud = new SortedSet<string>();
            void Add(params string[] a) { foreach (var x in a) aud.Add(x); }
            if (Lv("general public|beginner|introductory") || "GP".Contains(sub)) Add("youth", "pro", "fam", "sen");
            if (Lv("educator|k–12|school|education") || sub == 'D') Add("edu", "youth");
            if (Lv("youth|student")) Add("youth");
            if (sub == 'B' || Lv("business|executive|compliance")) Add("pro", "ent");
            if ("EIXH".Contains(sub) || Lv("professional|developer|scientist|associate")) Add("pro");
            if ("EI".Contains(sub) && level != "adv") Add("youth");
            if (sub == 'G' && !Regex.IsMatch(title, "framework|certif", RegexOptions.IgnoreCase)) Add("vol");
            bool Ti(string p) => Regex.IsMatch(title, p, RegexOptions.IgnoreCase);
            var fmt = Ti("framework") ? "Document / guide" : Ti("tutorial|cookbook|knowledge cards|for beginners") ? "Tutorial"
                : Ti("academy|learning hub|business school|future of ai|ai for education|skills passport") ? "External AI tool / website" : "External course";
            var tags = new List<string> { Sub[sub].ToLowerInvariant() };
            if (cost.StartsWith("Free", StringComparison.OrdinalIgnoreCase)) tags.Add("free");
            if (Regex.IsMatch(cert + title, "certif", RegexOptions.IgnoreCase)) tags.Add("certification");
            if (Ti("framework")) tags.Add("framework");
            if (Ti("prompt")) tags.Add("prompting");
            var ok = ValidUrl(url);
            var dup = !seen.Add(url.ToLowerInvariant().TrimEnd('/'));
            list.Add(new Resource
            {
                Title = title, SourceOrg = org, Url = url, Format = fmt, Topic = Sub[sub], Category = code[0] == 'U' ? "Understanding AI" : "Leveraging AI",
                Summary = $"{fmt} from {org} on {Sub[sub].ToLowerInvariant()}.{(lv.Length > 0 ? $" Stated audience: {lv}." : "")}{(pre.Length > 0 && pre != "None" ? $" Needs: {pre}." : "")}",
                Level = level, StatedAudience = N(lv), Language = "en", DurationText = N(len), DurationBucket = DurationBucket(len),
                CostType = cost.Length == 0 ? null : cost.StartsWith("Free", StringComparison.OrdinalIgnoreCase) ? "free" : "paid", CostText = N(cost),
                Credential = N(cert), Prerequisites = N(pre), CoversPrivacy = pe[0] == 'Y', EthicsCoverage = pe[1] == 'Y' ? "Yes" : pe[1] == 'I' ? "Indirectly" : "No",
                Audiences = [.. aud], Tags = tags, Status = ok ? Status.Published : Status.Draft,
                Note = ok ? null : "The supplied link is not a valid web address. Correct it before publishing.", PossibleDuplicate = dup,
                IsFeatured = Regex.IsMatch(title, "^(AI for Everyone|Elements of AI|Anthropic AI Fluency|Google Prompting Course|AI for Everyday Life|Microsoft AI for Beginners)"),
                IsInstitutional = sub == 'D' || Ti("framework"), Board = sub == 'D' ? "Schools & education" : "All institutions",
                Owner = "Content team", CreatedAt = now.AddSeconds(i - lines.Count), UpdatedAt = now, ReviewedAt = now, ReviewDueAt = due,
            });
        }

        var guide = JsonSerializer.Deserialize<Dictionary<string, string[]>>(await File.ReadAllTextAsync(Path.Combine(seedDir, "guide.json")))!;
        var guides = guide.Select(g => new Resource
        {
            Title = g.Value[0], Body = g.Value[1], Summary = g.Value[1].Split('\n')[0], Format = "Document / guide", Topic = "General AI Knowledge", Category = "Understanding AI",
            Level = "beg", StatedAudience = "Everyone", Language = g.Key, DurationText = "3 minutes", DurationBucket = "short", CostType = "free", CostText = "Free",
            Prerequisites = "None", CoversPrivacy = true, EthicsCoverage = "Yes", SourceOrg = "AI Knowledge Portal (sample native content)", Audiences = ["edu", "ent", "fam", "pro", "sen", "vol", "youth"],
            Tags = ["safety", "free"], Status = Status.Published, IsFeatured = g.Key == "en", IsInstitutional = true, Board = "All institutions", Owner = "Content team",
            Note = "Sample guide written for launch testing. Review the wording, especially Urdu and Gujarati, before real use.",
            CreatedAt = now, UpdatedAt = now, ReviewedAt = now, ReviewDueAt = due,
        }).ToList();

        db.Resources.AddRange(list);
        db.Resources.AddRange(guides);
        await db.SaveChangesAsync();
        foreach (var r in list) r.FamilyId = r.Id;
        foreach (var g in guides) g.FamilyId = guides[0].Id;
        await db.SaveChangesAsync();

        int Id(string prefix) => list.First(r => r.Title.StartsWith(prefix)).Id;
        LearningPath Path_(string t, string d, string lvl, params int[] ids) => new()
        {
            Title = t, Description = d, Level = lvl, Status = Status.Published,
            Items = ids.Select((id, n) => new LearningPathItem { ResourceId = id, Position = n }).ToList(),
        };
        db.LearningPaths.AddRange(
            Path_("Start here: AI basics", "A gentle first route for anyone new to AI.", "beg", guides[0].Id, Id("Elements of AI"), Id("AI for Everyone"), Id("AI for Everyday Life"), Id("Anthropic AI Fluency")),
            Path_("Everyday productivity with AI", "Learn to prompt well and use assistants in daily work.", "beg", Id("Google Prompting Course"), Id("Prompting Essentials"), Id("Claude for You"), Id("Manus AI Tutorial")),
            Path_("AI for business owners", "What AI means for strategy, operations and responsible use in a business.", "beg", Id("AI Foundations for Business Professionals"), Id("Coursera – AI Ethics in Business"), Id("Microsoft AI Business School"), Id("Wharton")),
            Path_("Start building with AI", "For learners who code or want to: from first models to LLM applications.", "int", Id("Microsoft AI for Beginners"), Id("ChatGPT Prompt Engineering"), Id("LangChain for LLM Apps"), Id("Hugging Face LLM Course"), Id("Vector Databases")));

        // Literacy assessment: one blueprint, three language versions sharing the same answer key.
        var tf = new Dictionary<string, List<string>> { ["en"] = ["True", "False"], ["ur"] = ["درست", "غلط"], ["gu"] = ["સાચું", "ખોટું"] };
        var aq = JsonSerializer.Deserialize<List<JsonElement>>(await File.ReadAllTextAsync(Path.Combine(seedDir, "assessment.json")))!;
        var assessment = new Quiz { Purpose = "assessment", Published = true, Version = "blueprint-1" };
        for (var i = 0; i < aq.Count; i++)
        {
            var q = aq[i];
            var isTf = q.TryGetProperty("tf", out _);
            var question = new Question
            {
                Type = isTf ? "tf" : q.TryGetProperty("sc", out _) ? "scenario" : "mc", Domain = q.GetProperty("d").GetString(), Position = i, CorrectIndex = q.GetProperty("a").GetInt32(),
                Verified = true, Status = "approved", Generator = "Written by hand (seed blueprint)", GeneratedAt = now, GeneratedBy = "Seed", ApprovedBy = "Seed (pending OD-04 sign-off)", ApprovedAt = now,
            };
            foreach (var lang in new[] { "en", "ur", "gu" })
            {
                var t = q.GetProperty(lang);
                question.Texts.Add(new QuestionText
                {
                    Language = lang, Text = t[0].GetString()!, Explanation = t[2].GetString()!, Reviewed = true,
                    Options = isTf ? tf[lang] : t[1].EnumerateArray().Select(o => o.GetString()!).ToList(),
                });
            }
            assessment.Questions.Add(question);
        }
        db.Quizzes.Add(assessment);

        Question Q(int pos, string text, int ans, string expl, string src, params string[] opts) => new()
        {
            Type = opts.Length == 2 ? "tf" : "mc", Position = pos, CorrectIndex = ans, SourceRef = src, Verified = true, Status = "approved",
            Generator = "Written by hand (seed)", GeneratedAt = now, GeneratedBy = "Seed", ApprovedBy = "Seed (review before real use)", ApprovedAt = now,
            Texts = [new QuestionText { Language = "en", Text = text, Options = [.. opts], Explanation = expl, Reviewed = true }],
        };
        db.Quizzes.Add(new Quiz
        {
            FamilyId = guides[0].Id, Purpose = "content", Published = true, TranscriptStatus = "text",
            Questions =
            [
                Q(0, "Which of these is safe to paste into a public AI tool?", 2, "The guide says to keep personal details, passwords and other people’s private information out of AI tools.", "Habit 1",
                    "A customer’s CNIC number", "Your banking password", "A general question about how to write a polite email", "A neighbour’s phone number"),
                Q(1, "An AI answer that sounds confident can still be wrong.", 0, "The guide says AI tools can sound confident and still be wrong, so important facts need checking.", "Habit 2", "True", "False"),
                Q(2, "A message asks you to send money urgently and includes a familiar voice. What does the guide advise?", 1, "Voices can be generated, so the guide advises confirming on a number you already know.", "Habit 4",
                    "Send it at once", "Confirm with the person on a number you already know", "Reply to the same message", "Ignore all future calls"),
            ],
        });
        db.Audit.Add(new AuditEvent { At = now, Actor = "System", Action = "Catalogue seeded", Detail = $"{list.Count} resources imported from the recommended-learning list" });
        await db.SaveChangesAsync();
        log.LogInformation("Seeded {Count} catalogue resources", list.Count);
    }

    static string? N(string s) => string.IsNullOrWhiteSpace(s) ? null : s;

    /// <summary>Creates staff accounts listed under Seed:Staff in configuration, if they do not already exist. Passwords come from configuration or secrets, never from source.</summary>
    static async Task SeedStaffAsync(PortalDb db, IConfiguration cfg, ILogger log)
    {
        var hasher = new PasswordHasher<User>();
        foreach (var s in cfg.GetSection("Seed:Staff").GetChildren())
        {
            string? email = s["Email"]?.Trim().ToLowerInvariant(), password = s["Password"], role = s["Role"];
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password) || !Roles.Staff.Contains(role)) continue;
            if (await db.Users.AnyAsync(u => u.Email == email)) continue;
            var u = new User { Email = email, Name = s["Name"] ?? email, Role = role!, CreatedAt = DateTime.UtcNow, VerifiedAt = DateTime.UtcNow };
            u.PasswordHash = hasher.HashPassword(u, password);
            db.Users.Add(u);
            log.LogInformation("Provisioned staff account {Email} as {Role}", email, role);
        }
        await db.SaveChangesAsync();
    }
}
