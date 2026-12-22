using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Insights;
using ChurchConnections.Domain.Import;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Abstractions.Import;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Data;

public partial class ChurchConnectionsContext
{
    private static void ConfigureRulesAndAssignments(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Rule>(rule =>
        {
            StoresEnum<Rule, Unit>(rule, nameof(Rule.Unit));
            StoresEnum<Rule, Continuity>(rule, nameof(Rule.Continuity));
            rule.HasOne(r => r.Team).WithMany().HasForeignKey(r => r.TeamId).IsRequired();
            rule.HasMany(r => r.AcceptedKinds).WithOne(j => j.Rule).HasForeignKey(j => j.RuleId).IsRequired();
            rule.HasMany(r => r.AcceptedReasons).WithOne(j => j.Rule).HasForeignKey(j => j.RuleId).IsRequired();
            rule.HasMany(r => r.CoveredMembershipStatuses).WithOne(j => j.Rule).HasForeignKey(j => j.RuleId).IsRequired();
            rule.HasMany(r => r.CoveredCircumstanceTypes).WithOne(j => j.Rule).HasForeignKey(j => j.RuleId).IsRequired();
            rule.ToTable(t => t.HasCheckConstraint("CK_Rules_IntervalDays", "\"IntervalDays\" > 0"));
        });

        modelBuilder.Entity<RuleAcceptedKind>(join =>
        {
            join.HasKey(j => new { j.RuleId, j.KindId });
            join.HasOne(j => j.Kind).WithMany().HasForeignKey(j => j.KindId).IsRequired();
        });
        modelBuilder.Entity<RuleAcceptedReason>(join =>
        {
            join.HasKey(j => new { j.RuleId, j.ReasonId });
            join.HasOne(j => j.Reason).WithMany().HasForeignKey(j => j.ReasonId).IsRequired();
        });
        modelBuilder.Entity<RuleCoveredMembershipStatus>(join =>
        {
            join.HasKey(j => new { j.RuleId, j.MembershipStatusId });
            join.HasOne(j => j.MembershipStatus).WithMany().HasForeignKey(j => j.MembershipStatusId).IsRequired();
        });
        modelBuilder.Entity<RuleCoveredCircumstanceType>(join =>
        {
            join.HasKey(j => new { j.RuleId, j.CircumstanceTypeId });
            join.HasOne(j => j.CircumstanceType).WithMany().HasForeignKey(j => j.CircumstanceTypeId).IsRequired();
        });

        modelBuilder.Entity<StandingAssignment>(standing =>
        {
            standing.HasOne(s => s.Team).WithMany().HasForeignKey(s => s.TeamId).IsRequired();
            standing.HasOne(s => s.Household).WithMany().HasForeignKey(s => s.HouseholdId).IsRequired(false);
            standing.HasOne(s => s.Person).WithMany().HasForeignKey(s => s.PersonId).IsRequired(false);
            // The Caregiver must be on the Team: a composite foreign key to the Team's Caregivers.
            standing.HasOne(s => s.Caregiver).WithMany().HasForeignKey(s => s.CaregiverId).IsRequired();
            standing.HasOne<TeamCaregiver>().WithMany().HasForeignKey(s => new { s.TeamId, s.CaregiverId })
                .HasPrincipalKey(c => new { c.TeamId, c.PersonId }).IsRequired();
            standing.HasIndex(s => new { s.TeamId, s.CaregiverId });
            // A Household has one Caregiver for the Team, whatever the number of Rules: at most one open row per Household per Team.
            standing.HasIndex(s => new { s.TeamId, s.HouseholdId }).IsUnique().HasFilter("\"HouseholdId\" IS NOT NULL AND NOT \"IsDeleted\"");
            standing.ToTable(t => t.HasCheckConstraint(
                "CK_StandingAssignments_HouseholdOrPerson",
                "(\"HouseholdId\" IS NULL) <> (\"PersonId\" IS NULL)"));
        });

        modelBuilder.Entity<Assignment>(assignment =>
        {
            assignment.HasOne(a => a.Caregiver).WithMany().HasForeignKey(a => a.CaregiverId).IsRequired();
            assignment.HasOne(a => a.Rule).WithMany().HasForeignKey(a => a.RuleId).IsRequired(false);
            assignment.HasOne(a => a.Person).WithMany().HasForeignKey(a => a.PersonId).IsRequired(false);
            assignment.HasOne(a => a.Household).WithMany().HasForeignKey(a => a.HouseholdId).IsRequired(false);
            assignment.HasOne(a => a.Need).WithMany().HasForeignKey(a => a.NeedId).IsRequired(false);
            assignment.HasOne<Login>().WithMany().HasForeignKey(a => a.MadeByLoginId).IsRequired();
            assignment.ToTable(t => t.HasCheckConstraint(
                "CK_Assignments_ForNeedOrForRule",
                "(\"NeedId\" IS NOT NULL AND \"RuleId\" IS NULL AND \"PersonId\" IS NULL AND \"HouseholdId\" IS NULL) " +
                "OR (\"NeedId\" IS NULL AND \"RuleId\" IS NOT NULL AND (\"PersonId\" IS NULL) <> (\"HouseholdId\" IS NULL))"));
        });
    }

    private static void ConfigureImportAndCoverage(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ImportRun>(run =>
        {
            run.HasOne(r => r.SourceSystem).WithMany().HasForeignKey(r => r.SourceSystemId).IsRequired();
            run.HasOne<Login>().WithMany().HasForeignKey(r => r.RanByLoginId).IsRequired();
        });

        modelBuilder.Entity<ImportColumnMapping>(mapping =>
        {
            MayStoreEnum<ImportColumnMapping, StandardImportField>(mapping, nameof(ImportColumnMapping.StandardField));
            mapping.HasOne(m => m.SourceSystem).WithMany().HasForeignKey(m => m.SourceSystemId).IsRequired();
            mapping.HasOne(m => m.CustomFieldDefinition).WithMany().HasForeignKey(m => m.CustomFieldDefinitionId).IsRequired(false);
            mapping.HasIndex(m => new { m.SourceSystemId, m.ColumnName }).IsUnique();
            // Neither set is "do not bring in", which is remembered too so the column is not offered as new again next month.
            mapping.ToTable(t => t.HasCheckConstraint(
                "CK_ImportColumnMappings_AtMostOneTarget",
                "\"StandardField\" IS NULL OR \"CustomFieldDefinitionId\" IS NULL"));
        });

        modelBuilder.Entity<ImportMembershipStatusValue>(value =>
        {
            value.HasOne(v => v.SourceSystem).WithMany().HasForeignKey(v => v.SourceSystemId).IsRequired();
            value.HasOne(v => v.MembershipStatus).WithMany().HasForeignKey(v => v.MembershipStatusId).IsRequired();
            value.HasIndex(v => new { v.SourceSystemId, v.SourceValue }).IsUnique();
        });

        modelBuilder.Entity<ImportFlag>(flag =>
        {
            StoresEnum<ImportFlag, ImportFlagReason>(flag, nameof(ImportFlag.Reason));
            flag.HasOne(f => f.Person).WithMany().HasForeignKey(f => f.PersonId).IsRequired();
            flag.HasOne(f => f.ImportRun).WithMany().HasForeignKey(f => f.ImportRunId).IsRequired();
        });

        modelBuilder.Entity<RuleCoverageCount>(count =>
        {
            count.HasOne(c => c.Rule).WithMany().HasForeignKey(c => c.RuleId).IsRequired();
            count.HasIndex(c => new { c.RuleId, c.Month }).IsUnique();
            count.ToTable(t =>
            {
                t.HasCheckConstraint("CK_RuleCoverageCounts_Month", "EXTRACT(DAY FROM \"Month\") = 1");
                t.HasCheckConstraint("CK_RuleCoverageCounts_Counts", "\"CurrentCount\" >= 0 AND \"CoveredCount\" >= \"CurrentCount\"");
            });
        });

        modelBuilder.Entity<UncoveredCount>(count =>
        {
            count.HasIndex(c => new { c.ChurchId, c.Month }).IsUnique();
            count.ToTable(t =>
            {
                t.HasCheckConstraint("CK_UncoveredCounts_Month", "EXTRACT(DAY FROM \"Month\") = 1");
                t.HasCheckConstraint("CK_UncoveredCounts_Count", "\"Count\" >= 0");
            });
        });
    }

    private static void ConfigureAudit(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditEntry>(entry =>
        {
            StoresEnum<AuditEntry, AuditAction>(entry, nameof(AuditEntry.Action));
            // The reason for JSON is stated on the properties: the before and after values differ per kind of record.
            entry.Property(e => e.BeforeJson).HasColumnType("jsonb");
            entry.Property(e => e.AfterJson).HasColumnType("jsonb");
            entry.HasIndex(e => new { e.ChurchId, e.RecordType, e.RecordId });
        });
    }
}
