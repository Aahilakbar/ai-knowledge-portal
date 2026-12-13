using Portal.Api.Data;
using Portal.Api.Endpoints;
using Portal.Api.Services;

namespace Portal.Tests;

public class EngineTests
{
    static Question Q(int pos, int correct, string domain, string status = "approved", bool urReviewed = false) => new()
    {
        Id = pos + 1, Position = pos, CorrectIndex = correct, Domain = domain, Status = status,
        Texts =
        [
            new QuestionText { Language = "en", Text = $"Q{pos}", Options = ["a", "b", "c"], Explanation = "because", Reviewed = true },
            new QuestionText { Language = "ur", Text = $"سوال {pos}", Options = ["ا", "ب", "ج"], Explanation = "کیونکہ", Reviewed = urReviewed },
        ],
    };

    [Fact] // FR-03.03: bands follow the configured thresholds
    public void Bands_follow_thresholds()
    {
        var s = new PortalSettings { IntermediateFrom = 45, AdvancedFrom = 78 };
        Assert.Equal("beg", s.Band(44));
        Assert.Equal("int", s.Band(45));
        Assert.Equal("int", s.Band(77));
        Assert.Equal("adv", s.Band(78));
    }

    [Fact] // FR-06.03, FR-03.04: scoring and per-domain totals
    public void Mark_scores_answers_and_domains()
    {
        var quiz = new Quiz { Questions = [Q(0, 1, "c"), Q(1, 0, "c"), Q(2, 2, "s")] };
        var (score, review, dom) = QuizEngine.Mark(quiz, "en", [1, 2, 2]);
        Assert.Equal(2, score);
        Assert.Equal(3, review.Count);
        Assert.Equal([1, 2], dom["c"]);
        Assert.Equal([1, 1], dom["s"]);
    }

    [Fact] // FR-09.07: a question that was never approved is never served or scored
    public void Unapproved_questions_are_never_served()
    {
        var quiz = new Quiz { Questions = [Q(0, 1, "c"), Q(1, 0, "c", status: "draft")] };
        Assert.Single(QuizEngine.Live(quiz));
        Assert.Equal(1, QuizEngine.Mark(quiz, "en", [1, 0]).Review.Count);
    }

    [Fact] // FR-09.08: a translation is used only after language review; otherwise English is shown
    public void Unreviewed_translation_falls_back_to_English()
    {
        Assert.Equal("en", QuizEngine.Text(Q(0, 1, "c"), "ur").Language);
        Assert.Equal("ur", QuizEngine.Text(Q(0, 1, "c", urReviewed: true), "ur").Language);
    }

    [Theory] // FR-08.02: only https links with a real host are publishable
    [InlineData("https://www.coursera.org/learn/ai-for-everyone", true)]
    [InlineData("http://generative-ai-for-data-scientists-ibm/", false)]
    [InlineData("", false)]
    public void Link_validation(string url, bool ok) => Assert.Equal(ok, Seeder.ValidUrl(url));

    [Theory]
    [InlineData("1 hour", "short")]
    [InlineData("6 weeks", "medium")]
    [InlineData("2 months (Self-paced, ~4–6 hours/week)", "long")]
    [InlineData("Self-paced", "self")]
    [InlineData("", null)]
    public void Duration_buckets(string text, string? bucket) => Assert.Equal(bucket, Seeder.DurationBucket(text));
}
