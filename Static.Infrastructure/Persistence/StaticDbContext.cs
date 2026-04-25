using System.Reflection;
using Static.Application.Common.Interfaces;
using Static.Domain.Entities;
using Static.Domain.Entities.Playground;
using Static.Domain.Entities.Srs;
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
    public DbSet<Lesson> Lesson => Set<Lesson>();
    public DbSet<CodeExample> CodeExample => Set<CodeExample>();
    public DbSet<UmlDiagram> UmlDiagram => Set<UmlDiagram>();

    // ── SRS Editor ────────────────────────────────────────────────────────────
    public DbSet<SrsTemplate> SrsTemplate => Set<SrsTemplate>();
    public DbSet<SrsTemplateSectionDefinition> SrsTemplateSectionDefinition => Set<SrsTemplateSectionDefinition>();
    public DbSet<SrsDocument> SrsDocument => Set<SrsDocument>();
    public DbSet<SrsSection> SrsSection => Set<SrsSection>();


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
