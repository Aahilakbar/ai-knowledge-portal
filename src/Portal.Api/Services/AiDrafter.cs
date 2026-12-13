using System.Text.Json;
using System.Text.RegularExpressions;
using Anthropic;
using Anthropic.Models.Messages;

namespace Portal.Api.Services;

public record MetaSuggestion(string? Title, string? Sum, string? Fmt, string? Topic, string? Lvl, string? Lang, List<string>? Tags);
public record DraftText(string? Q, List<string>? Opts, string? Expl);
public record DraftQuestion(string? Type, string? Q, List<string>? Opts, int? Ans, string? Expl, string? Ref, bool? Grounded, Dictionary<string, DraftText>? Tr);
public record QuizSpec(int Count, string Difficulty, List<string> Types, List<string> Languages, bool WeakSource);

public static class Catalogue
{
    public static readonly string[] Formats = ["Video", "Article / blog", "Tutorial", "External course", "Slides", "Document / guide", "Audio / podcast", "Quiz / assessment", "External AI tool / website"];
    public static readonly string[] Levels = ["beg", "int", "adv"];
    public static readonly string[] Audiences = ["youth", "pro", "ent", "fam", "sen", "vol", "edu"];
    public static readonly Dictionary<string, string> LanguageNames = new() { ["en"] = "English", ["ur"] = "Urdu", ["gu"] = "Gujarati" };
}

/// <summary>
/// Produces DRAFTS only (FR-08.03, FR-09.x, NFR-09). Uses Claude when Ai:ApiKey (or ANTHROPIC_API_KEY) is set;
/// otherwise falls back to a transparent rule-based generator. The returned generator label is stored as provenance.
/// </summary>
public class AiDrafter(IConfiguration cfg, ILogger<AiDrafter> log)
{
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    readonly string? _key = cfg["Ai:ApiKey"] ?? Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
    readonly string _model = cfg["Ai:Model"] ?? "claude-opus-5-5";
    public bool ModelAvailable => !string.IsNullOrWhiteSpace(_key);

    async Task<T?> AskJsonAsync<T>(string prompt) where T : class
    {
        if (!ModelAvailable) return null;
        try
        {
            AnthropicClient client = new() { ApiKey = _key };
            var response = await client.Messages.Create(new MessageCreateParams
            {
                Model = _model,
                MaxTokens = 16000,
                Messages = [new UserMessageParam { Content = prompt }],
            });
            // A refusal or an empty reply yields no text; the caller then uses the rule-based draft.
            var text = string.Concat(response.Content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text));
            int a = text.IndexOfAny(['[', '{']), z = text.LastIndexOfAny([']', '}']);
            return a < 0 || z <= a ? null : JsonSerializer.Deserialize<T>(text[a..(z + 1)], Json);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "AI draft failed; using the rule-based fallback");
            return null;
        }
    }

    public async Task<(MetaSuggestion Value, string Generator)> SuggestMetadataAsync(string url, string text, PortalSettings s)
    {
        var ai = await AskJsonAsync<MetaSuggestion>(
            "Suggest catalogue metadata for a learning resource. You cannot open links; use only the URL text and the pasted text. " +
            "Reply with only a JSON object: {\"title\":string,\"sum\":string (max 40 words),\"fmt\":one of " + JsonSerializer.Serialize(Catalogue.Formats) +
            ",\"topic\":one of " + JsonSerializer.Serialize(s.Topics) + ",\"lvl\":\"beg\"|\"int\"|\"adv\",\"lang\":\"en\"|\"ur\"|\"gu\" (language the content itself is written in),\"tags\":[up to 5 short strings]}.\n\n" +
            $"URL: {url}\n\nText:\n{(text.Length > 6000 ? text[..6000] : text)}");
        if (ai is not null) return (ai, $"Claude ({_model}) suggestion");

        var slug = Regex.Replace(Regex.Replace(url.Split('?')[0].TrimEnd('/').Split('/').LastOrDefault() ?? "", @"\.\w+$", ""), "[-_]+", " ").Trim();
        var hay = (slug + " " + text).ToLowerInvariant();
        bool Has(string pattern) => Regex.IsMatch(hay, pattern);
        var first = text.Split('\n')[0].Trim();
        var flat = Regex.Replace(text, @"\s+", " ").Trim();
        return (new MetaSuggestion(
            first.Length > 0 ? (first.Length > 90 ? first[..90] : first) : System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(slug),
            flat.Length > 220 ? flat[..220] : flat,
            Regex.IsMatch(url, "youtu|vimeo") ? "Video" : url.Contains(".pdf") ? "Document / guide" : Has("course|learn|certificate") ? "External course" : "Article / blog",
            Has("ethic|bias|responsible") ? "AI Ethics" : Has("business|market|strategy") ? "AI for Business" : Has("teach|school|educat") ? "AI for Education"
                : Has("prompt|productiv") ? "Personal Productivity" : Has("python|code|model|llm|engineer") ? "AI Engineering" : "General AI Knowledge",
            Has("advanced|graduate") ? "adv" : Has("intermediate|python|developer") ? "int" : "beg",
            Regex.IsMatch(text, "[઀-૿]") ? "gu" : Regex.IsMatch(text, "[؀-ۿ]") ? "ur" : "en",
            []), "Rule-based suggestion (no AI model configured)");
    }

    public async Task<(List<DraftQuestion> Value, string Generator)> DraftQuestionsAsync(string source, QuizSpec spec)
    {
        var langs = spec.Languages.Where(l => l is "ur" or "gu").ToList();
        var tr = langs.Count == 0 ? "" : ",\"tr\":{" + string.Join(",", langs.Select(l => $"\"{l}\":{{\"q\":string,\"opts\":[string],\"expl\":string}}")) + "} (" +
            string.Join(" and ", langs.Select(l => Catalogue.LanguageNames[l])) + " versions with the same meaning and the same option order)";
        var ai = await AskJsonAsync<List<DraftQuestion>>(
            $"Draft {spec.Count} quiz question(s) for a human reviewer. Use ONLY the source below; do not add outside facts. Difficulty: {spec.Difficulty}. " +
            $"Allowed types: {string.Join(", ", spec.Types)} (mc = 4 options, tf = options [\"True\",\"False\"], scenario = short realistic situation with 4 options). " +
            "Reply with only a JSON array of objects: {\"type\":\"mc\"|\"tf\"|\"scenario\",\"q\":string,\"opts\":[string],\"ans\":zero-based index of the correct option," +
            "\"expl\":one sentence grounded in the source,\"ref\":where in the source the answer is found (section, sentence or [mm:ss] timestamp; empty string if none)," +
            "\"grounded\":true only if the source clearly supports the answer" + tr + "}.\n\n" +
            $"Source{(spec.WeakSource ? " (catalogue details only; mark grounded false unless truly supported)" : "")}:\n{(source.Length > 12000 ? source[..12000] : source)}");
        if (ai is not null) return (ai.Take(spec.Count).ToList(), $"Claude ({_model}) draft");

        var sentences = Regex.Split(Regex.Replace(source, @"\s+", " "), @"(?<=[.!?۔])\s+").Where(x => x.Length is > 40 and < 260).Take(spec.Count).ToList();
        return (sentences.Select((sent, i) =>
        {
            var ts = Regex.Match(sent, @"\[(\d{1,2}:\d{2})\]");
            return new DraftQuestion("tf", "True or false: " + Regex.Replace(sent, @"\[\d{1,2}:\d{2}\]\s*", ""), ["True", "False"], 0,
                "This statement appears in the source.", ts.Success ? "Timestamp " + ts.Groups[1].Value : spec.WeakSource ? "" : $"Source sentence {i + 1}", !spec.WeakSource, null);
        }).ToList(), "Rule-based draft (no AI model configured)");
    }
}
