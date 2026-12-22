using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Data;

public partial class ChurchConnectionsContext
{
    private static void ConfigureSettings(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Church>(church =>
        {
            // The Fine tuning values are columns of the Church table (ADR 0011), one value each.
            church.ComplexProperty(c => c.FineTuning);
            church.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Churches_TimelineMonths", "\"TimelineMonths\" IN (6, 12, 18, 24)");
                t.HasCheckConstraint("CK_Churches_ImportReminderDays", "\"ImportReminderDays\" > 0");
                CheckFineTuning(t, nameof(FineTuningValues.DueSoonSharePercent), FineTuningLimits.DueSoonSharePercent);
                CheckFineTuning(t, nameof(FineTuningValues.DueSoonFewestDays), FineTuningLimits.DueSoonFewestDays);
                CheckFineTuning(t, nameof(FineTuningValues.DueSoonMostDays), FineTuningLimits.DueSoonMostDays);
                CheckFineTuning(t, nameof(FineTuningValues.SmallSetMostCaregivers), FineTuningLimits.SmallSetMostCaregivers);
                CheckFineTuning(t, nameof(FineTuningValues.CircumstanceReviewLeadDays), FineTuningLimits.CircumstanceReviewLeadDays);
                CheckFineTuning(t, nameof(FineTuningValues.InsightsMinimumConnectionsWithMood), FineTuningLimits.InsightsMinimumConnectionsWithMood);
                CheckFineTuning(t, nameof(FineTuningValues.InsightsLittleLatePercent), FineTuningLimits.InsightsLittleLatePercent);
                CheckFineTuning(t, nameof(FineTuningValues.ContinuityWindowConnections), FineTuningLimits.ContinuityWindowConnections);
                t.HasCheckConstraint("CK_Churches_DueSoonDaysInOrder", "\"FineTuning_DueSoonFewestDays\" <= \"FineTuning_DueSoonMostDays\"");
            });
        });

        modelBuilder.Entity<Team>(team =>
        {
            StoresEnum<Team, TeamType>(team, nameof(Team.Type));
            // The Coordinator must also be one of the Team's Caregivers: DatabaseConstraints adds that composite foreign key.
            team.HasOne<Person>().WithMany().HasForeignKey(t => t.CoordinatorId).IsRequired(false);
            team.HasMany(t => t.Caregivers).WithOne(c => c.Team).HasForeignKey(c => c.TeamId).IsRequired();
        });

        modelBuilder.Entity<TeamCaregiver>(caregiver =>
        {
            caregiver.HasOne(c => c.Person).WithMany().HasForeignKey(c => c.PersonId).IsRequired();
            // A Person is on a Team once: a removed Caregiver who returns has IsDeleted cleared and is not added again.
            // It is also the key a Standing assignment and a Team's Coordinator point at.
            caregiver.HasIndex(c => new { c.TeamId, c.PersonId }).IsUnique();
        });

        modelBuilder.Entity<Kind>(kind =>
        {
            StoresEnum<Kind, KindPicture>(kind, nameof(Kind.Picture));
            StoresEnum<Kind, KindColor>(kind, nameof(Kind.Color));
        });

        modelBuilder.Entity<MoodAnchor>(anchor =>
        {
            anchor.HasKey(a => new { a.ChurchId, a.Face });
            anchor.ToTable(t => t.HasCheckConstraint("CK_MoodAnchors_Face", "\"Face\" BETWEEN 1 AND 5"));
        });
    }

    private static void CheckFineTuning(Microsoft.EntityFrameworkCore.Metadata.Builders.TableBuilder<Church> table, string property, FineTuningRange range)
    {
        var column = $"\"FineTuning_{property}\"";
        var step = range.Step > 1 ? $" AND ({column} - {range.Lowest}) % {range.Step} = 0" : string.Empty;
        table.HasCheckConstraint($"CK_Churches_{property}", $"{column} BETWEEN {range.Lowest} AND {range.Highest}{step}");
    }

    private static void ConfigureAccess(ModelBuilder modelBuilder)
    {
        // The Identity tables hold what Identity keeps for a Login. A Login is its own table here, and a church's
        // sign-in email is unique within the church and not across all of them.
        modelBuilder.Entity<Login>(login =>
        {
            login.ToTable("Logins");
            var userNameIndex = login.Metadata.GetIndexes().Single(i => i.Properties.Count == 1 && i.Properties[0].Name == nameof(Login.NormalizedUserName));
            login.Metadata.RemoveIndex(userNameIndex);
            login.HasIndex(l => new { l.ChurchId, l.NormalizedUserName }).IsUnique().HasDatabaseName("UserNameIndex");
            login.HasOne(l => l.Role).WithMany().HasForeignKey(l => l.RoleId).IsRequired();
            login.HasOne(l => l.Person).WithMany().HasForeignKey(l => l.PersonId).IsRequired(false);
            // A Person has at most one Login that is not removed.
            login.HasIndex(l => l.PersonId).IsUnique().HasFilter("\"PersonId\" IS NOT NULL AND NOT \"IsDeleted\"");
            login.HasOne<Login>().WithMany().HasForeignKey(l => l.InvitedByLoginId).IsRequired(false);
        });
        modelBuilder.Entity<Microsoft.AspNetCore.Identity.IdentityUserClaim<int>>().ToTable("LoginClaims");
        modelBuilder.Entity<Microsoft.AspNetCore.Identity.IdentityUserLogin<int>>().ToTable("LoginExternalLogins");
        modelBuilder.Entity<Microsoft.AspNetCore.Identity.IdentityUserToken<int>>().ToTable("LoginTokens");

        modelBuilder.Entity<Role>(role =>
        {
            MayStoreEnum<Role, BuiltInRole>(role, nameof(Role.BuiltIn));
            // A Role's name is unique among the Roles that are not removed, so a removed Role's name can be used again.
            // The Service that adds a Role also compares names ignoring letter case.
            role.HasIndex(r => new { r.ChurchId, r.Name }).IsUnique().HasFilter("NOT \"IsDeleted\"");
            role.HasMany(r => r.Permissions).WithOne().HasForeignKey(p => p.RoleId).IsRequired();
        });

        modelBuilder.Entity<RolePermission>(permission =>
        {
            permission.HasKey(p => new { p.RoleId, p.Permission });
            StoresEnum<RolePermission, Permission>(permission, nameof(RolePermission.Permission));
        });

        modelBuilder.Entity<FieldPrivacy>(privacy =>
        {
            MayStoreEnum<FieldPrivacy, BuiltInField>(privacy, nameof(FieldPrivacy.BuiltInField));
            privacy.HasOne(p => p.CustomFieldDefinition).WithMany().HasForeignKey(p => p.CustomFieldDefinitionId).IsRequired(false);
            privacy.HasIndex(p => new { p.ChurchId, p.BuiltInField }).IsUnique().HasFilter("\"BuiltInField\" IS NOT NULL");
            privacy.HasIndex(p => p.CustomFieldDefinitionId).IsUnique().HasFilter("\"CustomFieldDefinitionId\" IS NOT NULL");
            privacy.HasMany(p => p.Roles).WithOne().HasForeignKey(r => r.FieldPrivacyId).IsRequired();
            privacy.ToTable(t => t.HasCheckConstraint(
                "CK_FieldPrivacies_OneFieldOnly",
                "(\"BuiltInField\" IS NULL) <> (\"CustomFieldDefinitionId\" IS NULL)"));
        });

        modelBuilder.Entity<FieldPrivacyRole>(role =>
        {
            role.HasKey(r => new { r.FieldPrivacyId, r.RoleId });
            role.HasOne(r => r.Role).WithMany().HasForeignKey(r => r.RoleId).IsRequired();
        });
    }
}
