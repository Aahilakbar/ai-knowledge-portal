using System.ComponentModel.DataAnnotations;

namespace Portal.Api.Data;

public static class Roles
{
    public const string Learner = "learner", Content = "content", Super = "super", Coordinator = "coordinator";
    public static readonly string[] Staff = [Content, Super, Coordinator];
}

public static class Status
{
    public const string Draft = "draft", Review = "review", Published = "published", Unpublished = "unpublished", Archived = "archived";
    public static readonly string[] All = [Draft, Review, Published, Unpublished, Archived];
}

public class User
{
    public int Id { get; set; }
    [MaxLength(254)] public string Email { get; set; } = "";
    [MaxLength(120)] public string Name { get; set; } = "";
    [MaxLength(20)] public string Role { get; set; } = Roles.Learner;
    public string? PasswordHash { get; set; }
    [MaxLength(80)] public string? Country { get; set; }
    [MaxLength(20)] public string? AgeGroup { get; set; }
    [MaxLength(120)] public string? Background { get; set; }
    [MaxLength(5)] public string Language { get; set; } = "en";
    [MaxLength(5)] public string? SelfLevel { get; set; }
    public List<string> Segments { get; set; } = [];
    public List<string> Interests { get; set; } = [];
    public bool OutreachConsent { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public DateTime? DeletionRequestedAt { get; set; }
}

/// <summary>Append-only record of each outreach-consent decision and the notice version it was made under.</summary>
public class ConsentRecord
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public bool Granted { get; set; }
    [MaxLength(40)] public string NoticeVersion { get; set; } = "";
    public DateTime At { get; set; }
}

public class LoginCode
{
    public int Id { get; set; }
    [MaxLength(254)] public string Email { get; set; } = "";
    [MaxLength(64)] public string CodeHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public bool Used { get; set; }
    // Pending registration details, applied only once the code is verified.
    [MaxLength(120)] public string? Name { get; set; }
    [MaxLength(80)] public string? Country { get; set; }
    public bool Consent { get; set; }
}

/// <summary>One language/format variant of a learning resource. Variants of the same topic share a FamilyId.</summary>
public class Resource
{
    public int Id { get; set; }
    public int FamilyId { get; set; }
    [MaxLength(300)] public string Title { get; set; } = "";
    [MaxLength(2000)] public string Summary { get; set; } = "";
    public string? Body { get; set; }
    [MaxLength(1000)] public string? Url { get; set; }
    [MaxLength(200)] public string? FileName { get; set; }
    /// <summary>Optional thumbnail uploaded by staff; the web app draws a topic cover when this is empty.</summary>
    [MaxLength(200)] public string? ImageFile { get; set; }
    /// <summary>Address of the provider's own share-preview image, shown from their site when no thumbnail is uploaded.</summary>
    [MaxLength(1000)] public string? ImageUrl { get; set; }
    [MaxLength(40)] public string Format { get; set; } = "";
    [MaxLength(80)] public string Topic { get; set; } = "";
    [MaxLength(40)] public string? Category { get; set; }
    [MaxLength(5)] public string Level { get; set; } = "";
    /// <summary>Language of the content itself, independent of the interface language.</summary>
    [MaxLength(5)] public string Language { get; set; } = "";
    [MaxLength(120)] public string? DurationText { get; set; }
    [MaxLength(10)] public string? DurationBucket { get; set; }
    [MaxLength(10)] public string? CostType { get; set; }
    [MaxLength(120)] public string? CostText { get; set; }
    [MaxLength(120)] public string? Credential { get; set; }
    [MaxLength(200)] public string? Prerequisites { get; set; }
    [MaxLength(200)] public string? StatedAudience { get; set; }
    public bool? CoversPrivacy { get; set; }
    [MaxLength(20)] public string? EthicsCoverage { get; set; }
    [MaxLength(200)] public string SourceOrg { get; set; } = "";
    public List<string> Audiences { get; set; } = [];
    public List<string> Tags { get; set; } = [];
    [MaxLength(20)] public string Status { get; set; } = Data.Status.Draft;
    public bool IsFeatured { get; set; }
    public bool IsInstitutional { get; set; }
    [MaxLength(80)] public string? Board { get; set; }
    [MaxLength(120)] public string? Owner { get; set; }
    [MaxLength(400)] public string? Note { get; set; }
    public bool PossibleDuplicate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime? ReviewDueAt { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = [];
}

public class LearningPath
{
    public int Id { get; set; }
    [MaxLength(200)] public string Title { get; set; } = "";
    [MaxLength(1000)] public string Description { get; set; } = "";
    [MaxLength(5)] public string Level { get; set; } = "beg";
    [MaxLength(20)] public string Status { get; set; } = Data.Status.Draft;
    public List<LearningPathItem> Items { get; set; } = [];
}

public class LearningPathItem
{
    public int Id { get; set; }
    public int LearningPathId { get; set; }
    public int ResourceId { get; set; }
    public int Position { get; set; }
}

/// <summary>One engine for both purposes: "content" quizzes hang off a resource family, the "assessment" quiz is the literacy blueprint.</summary>
public class Quiz
{
    public int Id { get; set; }
    public int? FamilyId { get; set; }
    [MaxLength(20)] public string Purpose { get; set; } = "content";
    public bool Published { get; set; }
    [MaxLength(10)] public string? TranscriptStatus { get; set; }
    public bool VisualFlag { get; set; }
    [MaxLength(40)] public string? Version { get; set; }
    public List<Question> Questions { get; set; } = [];
}

public class Question
{
    public int Id { get; set; }
    public int QuizId { get; set; }
    [MaxLength(10)] public string Type { get; set; } = "mc";
    [MaxLength(5)] public string? Domain { get; set; }
    public int Position { get; set; }
    public int? CorrectIndex { get; set; }
    [MaxLength(200)] public string? SourceRef { get; set; }
    public bool WeakEvidence { get; set; }
    public bool Verified { get; set; }
    [MaxLength(10)] public string Status { get; set; } = "draft";
    [MaxLength(120)] public string Generator { get; set; } = "";
    public DateTime GeneratedAt { get; set; }
    [MaxLength(120)] public string GeneratedBy { get; set; } = "";
    [MaxLength(120)] public string? EditedBy { get; set; }
    [MaxLength(120)] public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public List<QuestionText> Texts { get; set; } = [];
    [Timestamp] public byte[] RowVersion { get; set; } = [];
}

/// <summary>Wording of a question in one language. All languages share the question's CorrectIndex and option order.</summary>
public class QuestionText
{
    public int Id { get; set; }
    public int QuestionId { get; set; }
    [MaxLength(5)] public string Language { get; set; } = "en";
    public string Text { get; set; } = "";
    public List<string> Options { get; set; } = [];
    public string Explanation { get; set; } = "";
    public bool Reviewed { get; set; }
}

public class Attempt
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int QuizId { get; set; }
    [MaxLength(20)] public string Purpose { get; set; } = "content";
    public int? ResourceId { get; set; }
    public int Score { get; set; }
    public int Total { get; set; }
    public int Percent { get; set; }
    [MaxLength(5)] public string? Band { get; set; }
    [MaxLength(200)] public string? DomainJson { get; set; }
    [MaxLength(5)] public string Language { get; set; } = "en";
    [MaxLength(40)] public string? Version { get; set; }
    public DateTime At { get; set; }
}

public class SavedResource { public int UserId { get; set; } public int ResourceId { get; set; } public DateTime At { get; set; } }

public class ProgressRecord
{
    public int UserId { get; set; }
    public int ResourceId { get; set; }
    [MaxLength(5)] public string Status { get; set; } = "ip";
    public DateTime UpdatedAt { get; set; }
}

public class ContentFeedback
{
    public int Id { get; set; }
    public int ResourceId { get; set; }
    public int Rating { get; set; }
    [MaxLength(500)] public string? Comment { get; set; }
    public DateTime At { get; set; }
}

public class InstitutionalRequest
{
    public int Id { get; set; }
    [MaxLength(200)] public string Organisation { get; set; } = "";
    [MaxLength(2000)] public string Purpose { get; set; } = "";
    [MaxLength(254)] public string ReplyEmail { get; set; } = "";
    [MaxLength(20)] public string Status { get; set; } = "New";
    [MaxLength(40)] public string NoticeVersion { get; set; } = "";
    public DateTime At { get; set; }
}

/// <summary>Anonymous usage event. Deliberately carries no user id, IP address or location.</summary>
public class AnalyticsEvent
{
    public long Id { get; set; }
    public DateTime At { get; set; }
    [MaxLength(20)] public string Type { get; set; } = "";
    public int? ResourceId { get; set; }
    public bool Registered { get; set; }
}

public class AuditEvent
{
    public long Id { get; set; }
    public DateTime At { get; set; }
    public int? ActorId { get; set; }
    [MaxLength(160)] public string Actor { get; set; } = "";
    [MaxLength(80)] public string Action { get; set; } = "";
    [MaxLength(40)] public string? EntityType { get; set; }
    public int? EntityId { get; set; }
    [MaxLength(600)] public string? Detail { get; set; }
}

public class Setting
{
    [Key, MaxLength(40)] public string Key { get; set; } = "";
    public string Value { get; set; } = "";
}
