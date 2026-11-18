using System.Reflection;
using Static.Application.Common.Interfaces;
using Static.Domain.Entities;
using Static.Domain.Entities.Playground;
using Static.Domain.Entities.Srs;
using Static.Domain.Entities.Wbs;
using Static.EntityFrameworkCore.Extensions;
using Static.Infrastructure.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Static.Infrastructure.Persistence.Interceptors;

namespace Static.Infrastructure.Persistence;

public class StaticDbContext(
    DbContextOptions<StaticDbContext> options,
    IMediator? mediator = null,
    AuditingSaveChangesInterceptor? auditingSaveChangesInterceptor = null)
    : DbContext(options), IStaticDbContext

{
    public DbSet<DefaultSetting> DefaultSetting => Set<DefaultSetting>();
    public DbSet<UserNotificationSocket> UserNotificationSocket => Set<UserNotificationSocket>();
    public DbSet<UserNotification> UserNotification => Set<UserNotification>();
    public DbSet<User> User => Set<User>();
    public DbSet<UserLoginAttempt> UserLoginAttempt => Set<UserLoginAttempt>();
    public DbSet<TeacherInvitation> TeacherInvitation => Set<TeacherInvitation>();
    public DbSet<UserAvatar> UserAvatar => Set<UserAvatar>();
    public DbSet<FeatureFlag> FeatureFlag => Set<FeatureFlag>();
    public DbSet<Lesson> Lesson => Set<Lesson>();
    public DbSet<CodeExample> CodeExample => Set<CodeExample>();
    public DbSet<LessonContentBlock> LessonContentBlock => Set<LessonContentBlock>();
    public DbSet<CodingChallenge> CodingChallenge => Set<CodingChallenge>();
    public DbSet<QuizQuestion> QuizQuestion => Set<QuizQuestion>();
    public DbSet<LessonProgress> LessonProgress => Set<LessonProgress>();
    public DbSet<UmlDiagram> UmlDiagram => Set<UmlDiagram>();

    // ── SRS Editor ────────────────────────────────────────────────────────────
    public DbSet<SrsTemplate> SrsTemplate => Set<SrsTemplate>();
    public DbSet<SrsTemplateSectionDefinition> SrsTemplateSectionDefinition => Set<SrsTemplateSectionDefinition>();
    public DbSet<SrsDocument> SrsDocument => Set<SrsDocument>();
    public DbSet<SrsSection> SrsSection => Set<SrsSection>();

    // ── WBS Planner ───────────────────────────────────────────────────────────
    public DbSet<WbsTemplate> WbsTemplate => Set<WbsTemplate>();
    public DbSet<WbsTemplateNode> WbsTemplateNode => Set<WbsTemplateNode>();
    public DbSet<WbsDocument> WbsDocument => Set<WbsDocument>();
    public DbSet<WbsNode> WbsNode => Set<WbsNode>();


    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(builder);
        builder.Entity<User>()
               .HasIndex(d => d.EmailAddress)
               .IsUnique();
        builder.Entity<User>()
               .HasIndex(d => d.NickName)
               .IsUnique();

        // Avatars — one row per user, keyed by the user's own id.
        builder.Entity<UserAvatar>(b =>
        {
            b.Property(x => x.Content).IsRequired();
            b.Property(x => x.ContentType)
             .HasMaxLength(Domain.Entities.UserAvatar.ContentTypeLength)
             .IsRequired();
        });

        // Feature flags — at most one live row per feature.
        builder.Entity<FeatureFlag>(b =>
        {
            b.HasIndex(x => x.Feature)
             .IsUnique()
             .HasFilter("\"IsDeleted\" = false");
        });

        // Teacher invitations
        builder.Entity<TeacherInvitation>(b =>
        {
            b.Property(x => x.Email).HasMaxLength(Domain.Entities.TeacherInvitation.EmailLength).IsRequired();
            b.Property(x => x.TokenHash).HasMaxLength(Domain.Entities.TeacherInvitation.TokenHashLength).IsRequired();
            b.Property(x => x.FirstName).HasMaxLength(Domain.Entities.TeacherInvitation.NameLength);
            b.Property(x => x.LastName).HasMaxLength(Domain.Entities.TeacherInvitation.NameLength);
            b.Property(x => x.Note).HasMaxLength(Domain.Entities.TeacherInvitation.NoteLength);

            // Redemption looks the invitation up by token hash alone, so this must be
            // unique and indexed. Not filtered on IsDeleted: a hash must never be
            // reusable, even after the row is soft-deleted.
            b.HasIndex(x => x.TokenHash).IsUnique();

            // Admin screens list by recipient and by state.
            b.HasIndex(x => x.Email);
            b.HasIndex(x => new { x.Status, x.ExpiresAt });
        });

        // Playground — JSON payloads are stored as jsonb
        builder.Entity<CodeExample>()
               .Property(e => e.WalkthroughSteps)
               .HasColumnType("jsonb");

        builder.Entity<LessonContentBlock>(b =>
        {
            b.Property(x => x.Data).HasColumnType("jsonb");
            b.Property(x => x.Title).HasMaxLength(200);
            b.HasIndex(x => new { x.LessonId, x.Step, x.OrderIndex });
            b.HasOne(x => x.Lesson)
             .WithMany(l => l.ContentBlocks)
             .HasForeignKey(x => x.LessonId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CodingChallenge>(b =>
        {
            b.Property(x => x.Hints).HasColumnType("jsonb");
            b.Property(x => x.TestCases).HasColumnType("jsonb");
            b.Property(x => x.Title).HasMaxLength(200);
            b.Property(x => x.Difficulty).HasMaxLength(50);
            b.Property(x => x.Language).HasMaxLength(50);
            b.HasOne(x => x.Lesson)
             .WithMany(l => l.Challenges)
             .HasForeignKey(x => x.LessonId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<QuizQuestion>(b =>
        {
            b.Property(x => x.Options).HasColumnType("jsonb");
            b.HasOne(x => x.Lesson)
             .WithMany(l => l.QuizQuestions)
             .HasForeignKey(x => x.LessonId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LessonProgress>(b =>
        {
            b.Property(x => x.VisitedSteps).HasColumnType("jsonb");
            b.Property(x => x.QuizAnswers).HasColumnType("jsonb");
            b.Property(x => x.ChallengesPassed).HasColumnType("jsonb");
            b.HasIndex(x => new { x.UserId, x.LessonId })
             .IsUnique()
             .HasFilter("\"IsDeleted\" = false");
            b.HasOne(x => x.Lesson)
             .WithMany()
             .HasForeignKey(x => x.LessonId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Lesson>(b =>
        {
            b.Property(l => l.Difficulty).HasMaxLength(50);
            b.Property(l => l.GroupName).HasMaxLength(100);

            // Every lesson list is "this subject, in order", optionally published only.
            b.HasIndex(l => new { l.Category, l.OrderIndex });
        });

        // ── Indexes for the queries every page runs ──────────────────────────────
        // Documents are always read as "mine, or published by a teacher": lists, search,
        // dashboards and moderation all filter on these columns.
        builder.Entity<UmlDiagram>(b =>
        {
            b.HasIndex(d => d.OwnerId);
            b.HasIndex(d => new { d.IsPublished, d.IsTeacherContent });
        });
        builder.Entity<SrsDocument>(b =>
        {
            b.HasIndex(d => d.OwnerId);
            b.HasIndex(d => new { d.IsPublished, d.IsTeacherContent });
        });
        builder.Entity<WbsDocument>(b =>
        {
            b.HasIndex(d => d.OwnerId);
            b.HasIndex(d => new { d.IsPublished, d.IsTeacherContent });
        });

        // The bell: one user's notifications, unread first, newest first.
        builder.Entity<UserNotification>()
               .HasIndex(n => new { n.UserId, n.IsSeen, n.CreationTime });

        // The admin dashboard counts and lists sign-ins by time.
        builder.Entity<UserLoginAttempt>()
               .HasIndex(a => a.CreationTime);

        // "Every student" (announcements, analytics) and the per-role user counts.
        builder.Entity<User>()
               .HasIndex(u => u.Role);

        // SRS relationships
        builder.Entity<SrsTemplate>()
               .HasMany(t => t.SectionDefinitions)
               .WithOne(s => s.Template)
               .HasForeignKey(s => s.TemplateId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SrsDocument>()
               .HasMany(d => d.Sections)
               .WithOne(s => s.Document)
               .HasForeignKey(s => s.DocumentId)
               .OnDelete(DeleteBehavior.Cascade);

        // WBS relationships
        builder.Entity<WbsTemplate>()
               .HasMany(t => t.Nodes)
               .WithOne(n => n.Template)
               .HasForeignKey(n => n.TemplateId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<WbsTemplateNode>()
               .HasOne<WbsTemplateNode>()
               .WithMany()
               .HasForeignKey(n => n.ParentNodeId)
               .OnDelete(DeleteBehavior.Restrict)
               .IsRequired(false);

        builder.Entity<WbsDocument>()
               .HasMany(d => d.Nodes)
               .WithOne(n => n.Document)
               .HasForeignKey(n => n.DocumentId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<WbsNode>()
               .HasOne<WbsNode>()
               .WithMany()
               .HasForeignKey(n => n.ParentNodeId)
               .OnDelete(DeleteBehavior.Restrict)
               .IsRequired(false);

        builder.ApplySoftDeleteQueryFilter();
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (auditingSaveChangesInterceptor != null)
        {
            optionsBuilder.AddInterceptors(auditingSaveChangesInterceptor);
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (mediator != null)
        {
            await mediator.DispatchDomainEvents(this);
        }
        return await base.SaveChangesAsync(cancellationToken);
    }
}
