using ChurchConnections.Abstractions.Settings;
using System.Linq.Expressions;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Import;
using ChurchConnections.Domain.Insights;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ChurchConnections.Domain.Data;

/// <summary>
/// The Entity Framework Core context for the whole schema. Everything below it is automatic, so no caller can forget it:
/// <list type="bullet">
/// <item>every <see cref="IChurchScoped"/> entity is filtered to the current church, and its church ID is set on insert (ADR 0008);</item>
/// <item>every <see cref="ISoftDeletable"/> entity is filtered to rows that are not deleted (ADR 0009), lifted only by <see cref="QueryFilterExtensions.IncludingDeleted{T}"/>;</item>
/// <item>every change to an <see cref="IAuditedRecord"/> is written to <see cref="AuditEntries"/> when the context saves.</item>
/// </list>
/// </summary>
/// <remarks>
/// Entities never leave Domain. Services create a context for each operation from the
/// <see cref="IDbContextFactory{TContext}"/> that <see cref="DomainServiceCollectionExtensions.AddChurchConnectionsDomain"/> registers.
/// Every enum stored in the database is mirrored by a table listed in <see cref="LookupEnums"/>. Migrations are in the
/// <c>Migrations</c> folder and are applied by an explicit command, never at application start.
/// </remarks>
public partial class ChurchConnectionsContext : IdentityUserContext<Login, int>
{
    private readonly IGetCurrentChurchAndLoginProcessor current;
    private readonly TimeProvider time;

    /// <summary>Creates a context.</summary>
    /// <param name="options">The context options, naming the database.</param>
    /// <param name="current">Says which church and Login the context works for.</param>
    /// <param name="time">The clock used to stamp audit entries.</param>
    public ChurchConnectionsContext(
        DbContextOptions<ChurchConnectionsContext> options,
        IGetCurrentChurchAndLoginProcessor current,
        TimeProvider time)
        : base(options)
    {
        this.current = current;
        this.time = time;
    }

    /// <summary>
    /// Creates a context that works for one church, for code that must act for a church other than the signed-in one,
    /// such as creating a new church. Every use needs a reason.
    /// </summary>
    /// <param name="options">The context options.</param>
    /// <param name="churchId">The church to work for, or <see langword="null"/> for none.</param>
    /// <param name="loginId">The Login to record on audit entries.</param>
    /// <param name="time">The clock.</param>
    /// <returns>A new context. The caller disposes it.</returns>
    public static ChurchConnectionsContext ForChurch(
        DbContextOptions<ChurchConnectionsContext> options, int? churchId, int? loginId, TimeProvider time) =>
        new(options, new FixedChurchAndLoginProcessor(churchId, loginId), time);

    /// <summary>The church the context is working for, or <see langword="null"/>. The church filter compares against it.</summary>
    public int? CurrentChurchId => current.Get().ChurchId;

    /// <summary>The Login the context is working for, or <see langword="null"/>.</summary>
    public int? CurrentLoginId => current.Get().LoginId;

    /// <summary>The churches. Not church-scoped.</summary>
    public DbSet<Church> Churches => Set<Church>();

    /// <summary>Households.</summary>
    public DbSet<Household> Households => Set<Household>();

    /// <summary>Persons.</summary>
    public DbSet<Person> Persons => Set<Person>();

    /// <summary>Membership statuses.</summary>
    public DbSet<MembershipStatus> MembershipStatuses => Set<MembershipStatus>();

    /// <summary>Circumstance types.</summary>
    public DbSet<CircumstanceType> CircumstanceTypes => Set<CircumstanceType>();

    /// <summary>Circumstances.</summary>
    public DbSet<Circumstance> Circumstances => Set<Circumstance>();

    /// <summary>Preferences.</summary>
    public DbSet<Preference> Preferences => Set<Preference>();

    /// <summary>Custom field definitions.</summary>
    public DbSet<CustomFieldDefinition> CustomFieldDefinitions => Set<CustomFieldDefinition>();

    /// <summary>Custom field values.</summary>
    public DbSet<CustomFieldValue> CustomFieldValues => Set<CustomFieldValue>();

    /// <summary>Teams.</summary>
    public DbSet<Team> Teams => Set<Team>();

    /// <summary>Team Caregivers.</summary>
    public DbSet<TeamCaregiver> TeamCaregivers => Set<TeamCaregiver>();

    /// <summary>Kinds.</summary>
    public DbSet<Kind> Kinds => Set<Kind>();

    /// <summary>Reasons.</summary>
    public DbSet<Reason> Reasons => Set<Reason>();

    /// <summary>Mood anchors.</summary>
    public DbSet<MoodAnchor> MoodAnchors => Set<MoodAnchor>();

    /// <summary>Connections.</summary>
    public DbSet<Connection> Connections => Set<Connection>();

    /// <summary>Connection Visitees.</summary>
    public DbSet<ConnectionVisitee> ConnectionVisitees => Set<ConnectionVisitee>();

    /// <summary>Needs.</summary>
    public DbSet<Need> Needs => Set<Need>();

    /// <summary>Rules.</summary>
    public DbSet<Rule> Rules => Set<Rule>();

    /// <summary>The Kinds Rules accept.</summary>
    public DbSet<RuleAcceptedKind> RuleAcceptedKinds => Set<RuleAcceptedKind>();

    /// <summary>The Reasons Rules accept.</summary>
    public DbSet<RuleAcceptedReason> RuleAcceptedReasons => Set<RuleAcceptedReason>();

    /// <summary>The Membership statuses Rules cover.</summary>
    public DbSet<RuleCoveredMembershipStatus> RuleCoveredMembershipStatuses => Set<RuleCoveredMembershipStatus>();

    /// <summary>The Circumstance types Rules cover.</summary>
    public DbSet<RuleCoveredCircumstanceType> RuleCoveredCircumstanceTypes => Set<RuleCoveredCircumstanceType>();

    /// <summary>Standing assignments.</summary>
    public DbSet<StandingAssignment> StandingAssignments => Set<StandingAssignment>();

    /// <summary>Assignments.</summary>
    public DbSet<Assignment> Assignments => Set<Assignment>();

    /// <summary>Logins. The Identity user set is <c>Users</c>; this is the same table.</summary>
    public DbSet<Login> Logins => Set<Login>();

    /// <summary>Roles.</summary>
    public DbSet<Role> Roles => Set<Role>();

    /// <summary>Role permissions.</summary>
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    /// <summary>Field privacy rows.</summary>
    public DbSet<FieldPrivacy> FieldPrivacies => Set<FieldPrivacy>();

    /// <summary>The Roles that may see each field.</summary>
    public DbSet<FieldPrivacyRole> FieldPrivacyRoles => Set<FieldPrivacyRole>();

    /// <summary>Source systems.</summary>
    public DbSet<SourceSystem> SourceSystems => Set<SourceSystem>();

    /// <summary>Import runs.</summary>
    public DbSet<ImportRun> ImportRuns => Set<ImportRun>();

    /// <summary>Import column mappings.</summary>
    public DbSet<ImportColumnMapping> ImportColumnMappings => Set<ImportColumnMapping>();

    /// <summary>Where each Source system's Membership status text lands.</summary>
    public DbSet<ImportMembershipStatusValue> ImportMembershipStatusValues => Set<ImportMembershipStatusValue>();

    /// <summary>Import flags.</summary>
    public DbSet<ImportFlag> ImportFlags => Set<ImportFlag>();

    /// <summary>The monthly Coverage counts per Rule.</summary>
    public DbSet<RuleCoverageCount> RuleCoverageCounts => Set<RuleCoverageCount>();

    /// <summary>The monthly church-wide Uncovered counts.</summary>
    public DbSet<UncoveredCount> UncoveredCounts => Set<UncoveredCount>();

    /// <summary>The audit table. Written by the context; read by a person, rarely.</summary>
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        LookupEnums.Configure(modelBuilder);
        ConfigurePeople(modelBuilder);
        ConfigureSettings(modelBuilder);
        ConfigureConnections(modelBuilder);
        ConfigureRulesAndAssignments(modelBuilder);
        ConfigureAccess(modelBuilder);
        ConfigureImportAndCoverage(modelBuilder);
        ConfigureAudit(modelBuilder);
        ApplyGlobalConventions(modelBuilder);
    }

    private void ApplyGlobalConventions(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().ToList())
        {
            if (entityType.BaseType is not null)
            {
                continue;
            }

            var clrType = entityType.ClrType;

            if (typeof(IChurchScoped).IsAssignableFrom(clrType))
            {
                // Compared as nullable so that with no current church the filter matches nothing.
                var parameter = Expression.Parameter(clrType, "row");
                var churchId = Expression.Convert(Expression.Property(parameter, nameof(IChurchScoped.ChurchId)), typeof(int?));
                var currentChurchId = Expression.Property(Expression.Constant(this), nameof(CurrentChurchId));
                modelBuilder.Entity(clrType).HasQueryFilter(
                    QueryFilterExtensions.ChurchFilter,
                    Expression.Lambda(Expression.Equal(churchId, currentChurchId), parameter));

                modelBuilder.Entity(clrType).HasOne(typeof(Church)).WithMany().HasForeignKey(nameof(IChurchScoped.ChurchId)).IsRequired();
            }

            if (typeof(ISoftDeletable).IsAssignableFrom(clrType))
            {
                var parameter = Expression.Parameter(clrType, "row");
                var notDeleted = Expression.Not(Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted)));
                modelBuilder.Entity(clrType).HasQueryFilter(
                    QueryFilterExtensions.SoftDeleteFilter,
                    Expression.Lambda(notDeleted, parameter));
            }
        }

        // Nothing referenced by history is erased, so no delete cascades; a delete that would orphan a row fails.
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(type => type.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    /// <inheritdoc />
    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        SaveChangesAsync(acceptAllChangesOnSuccess).GetAwaiter().GetResult();

    /// <inheritdoc />
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ChangeTracker.DetectChanges();
        ApplyChurchScope();
        RefuseFineTuningOutOfRange();

        var audit = AuditRecorder.Capture(ChangeTracker);
        if (audit.IsEmpty)
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        // The audit entries need the identifiers the first save generates, and must be kept or lost with the change.
        IDbContextTransaction? transaction = Database.CurrentTransaction is null
            ? await Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            var saved = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

            var churchId = CurrentChurchId!.Value;
            var entries = audit.ToEntries(churchId, CurrentLoginId, time.GetUtcNow());
            if (entries.Count > 0)
            {
                AuditEntries.AddRange(entries);
                await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            }

            if (transaction is not null)
            {
                await CommitAsync(transaction, cancellationToken);
            }

            return saved;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    /// <summary>
    /// Commits the transaction around an audited save. A constraint checked at commit (see <see cref="DatabaseConstraints"/>)
    /// fails here, so the failure is wrapped as the <see cref="DbUpdateException"/> every other refused write is.
    /// </summary>
    private static async Task CommitAsync(IDbContextTransaction transaction, CancellationToken cancellationToken)
    {
        try
        {
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Npgsql.PostgresException refusal)
        {
            throw new DbUpdateException(refusal.MessageText, refusal);
        }
    }

    /// <summary>
    /// Sets the church ID on a new row, and refuses to write a row of any other church. Reading is filtered by the
    /// query filter; this is the matching guard for writing.
    /// </summary>
    private void ApplyChurchScope()
    {
        var churchId = CurrentChurchId;
        foreach (var entry in ChangeTracker.Entries<IChurchScoped>().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
        {
            if (churchId is null)
            {
                throw new ChurchScopeException($"A {entry.Metadata.ClrType.Name} cannot be saved when there is no current church.");
            }

            var row = entry.Entity;
            if (entry.State == EntityState.Added && row.ChurchId == 0)
            {
                row.ChurchId = churchId.Value;
            }

            var originalChurchId = entry.State == EntityState.Added ? row.ChurchId : entry.Property(nameof(IChurchScoped.ChurchId)).OriginalValue;
            if (row.ChurchId != churchId.Value || (int?)originalChurchId != churchId.Value)
            {
                throw new ChurchScopeException(
                    $"A {entry.Metadata.ClrType.Name} of church {row.ChurchId} cannot be saved by church {churchId.Value}.");
            }
        }
    }

    private void RefuseFineTuningOutOfRange()
    {
        foreach (var entry in ChangeTracker.Entries<Church>().Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            var problems = entry.Entity.FineTuning.Validate();
            if (problems.Count > 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Church.FineTuning), string.Join(" ", problems));
            }
        }
    }
}
