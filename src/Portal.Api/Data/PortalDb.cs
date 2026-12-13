using Microsoft.EntityFrameworkCore;

namespace Portal.Api.Data;

public class PortalDb(DbContextOptions<PortalDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<ConsentRecord> ConsentRecords => Set<ConsentRecord>();
    public DbSet<LoginCode> LoginCodes => Set<LoginCode>();
    public DbSet<Resource> Resources => Set<Resource>();
    public DbSet<LearningPath> LearningPaths => Set<LearningPath>();
    public DbSet<LearningPathItem> LearningPathItems => Set<LearningPathItem>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuestionText> QuestionTexts => Set<QuestionText>();
    public DbSet<Attempt> Attempts => Set<Attempt>();
    public DbSet<SavedResource> SavedResources => Set<SavedResource>();
    public DbSet<ProgressRecord> ProgressRecords => Set<ProgressRecord>();
    public DbSet<ContentFeedback> Feedback => Set<ContentFeedback>();
    public DbSet<InstitutionalRequest> Requests => Set<InstitutionalRequest>();
    public DbSet<AnalyticsEvent> Events => Set<AnalyticsEvent>();
    public DbSet<AuditEvent> Audit => Set<AuditEvent>();
    public DbSet<Setting> Settings => Set<Setting>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(x => x.Email).IsUnique();
        b.Entity<User>().HasIndex(x => x.Role);
        b.Entity<ConsentRecord>().HasIndex(x => x.UserId);
        b.Entity<LoginCode>().HasIndex(x => new { x.Email, x.ExpiresAt });

        b.Entity<Resource>(e =>
        {
            e.HasIndex(x => new { x.Status, x.Topic });
            e.HasIndex(x => new { x.Status, x.Language, x.Level });
            e.HasIndex(x => new { x.Status, x.IsFeatured });
            e.HasIndex(x => x.FamilyId);
            e.HasIndex(x => x.ReviewDueAt);
            e.HasIndex(x => x.Url);
        });

        b.Entity<LearningPath>().HasMany(x => x.Items).WithOne().HasForeignKey(x => x.LearningPathId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<LearningPathItem>().HasIndex(x => new { x.LearningPathId, x.Position });
        b.Entity<LearningPathItem>().HasOne<Resource>().WithMany().HasForeignKey(x => x.ResourceId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<Quiz>().HasIndex(x => new { x.Purpose, x.FamilyId });
        b.Entity<Quiz>().Property(x => x.Published).IsConcurrencyToken();
        b.Entity<Quiz>().HasMany(x => x.Questions).WithOne().HasForeignKey(x => x.QuizId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Question>().HasMany(x => x.Texts).WithOne().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<QuestionText>().HasIndex(x => new { x.QuestionId, x.Language }).IsUnique();

        b.Entity<Attempt>().HasIndex(x => new { x.UserId, x.Purpose, x.At });
        b.Entity<Attempt>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<SavedResource>().HasKey(x => new { x.UserId, x.ResourceId });
        b.Entity<SavedResource>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ProgressRecord>().HasKey(x => new { x.UserId, x.ResourceId });
        b.Entity<ProgressRecord>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ConsentRecord>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<ContentFeedback>().HasIndex(x => new { x.ResourceId, x.At });
        b.Entity<AnalyticsEvent>().HasIndex(x => new { x.At, x.Type });
        b.Entity<AuditEvent>().HasIndex(x => x.At);
        b.Entity<AuditEvent>().HasIndex(x => new { x.EntityType, x.EntityId });
        b.Entity<InstitutionalRequest>().HasIndex(x => x.At);
    }
}
