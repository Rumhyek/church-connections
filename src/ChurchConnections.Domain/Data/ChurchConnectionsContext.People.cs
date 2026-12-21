using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChurchConnections.Domain.Data;

public partial class ChurchConnectionsContext
{
    /// <summary>
    /// Gives a column that stores an enum a required foreign key to the enum's lookup table, so the database refuses
    /// a value the code does not define. The tables are those of <see cref="LookupEnums"/>.
    /// </summary>
    private static void StoresEnum<TEntity, TEnum>(EntityTypeBuilder<TEntity> entity, string property)
        where TEntity : class
        where TEnum : struct, Enum =>
        entity.HasOne<EnumLookup<TEnum>>().WithMany().HasForeignKey(property).IsRequired();

    /// <summary>The same for an optional column, which is empty or holds a value the enum defines.</summary>
    private static void MayStoreEnum<TEntity, TEnum>(EntityTypeBuilder<TEntity> entity, string property)
        where TEntity : class
        where TEnum : struct, Enum =>
        entity.HasOne<EnumLookup<TEnum>>().WithMany().HasForeignKey(property).IsRequired(false);

    private static void ConfigurePeople(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Household>(household =>
        {
            household.HasIndex(h => new { h.ChurchId, h.SourceHouseholdKey }).IsUnique().HasFilter("\"SourceHouseholdKey\" IS NOT NULL");
        });

        modelBuilder.Entity<MembershipStatus>(status =>
        {
            status.HasIndex(s => new { s.ChurchId, s.Name });
        });

        modelBuilder.Entity<CircumstanceType>(type =>
        {
            type.ToTable(t => t.HasCheckConstraint(
                "CK_CircumstanceTypes_ReviewDaysOnlyWhenTemporary",
                "\"IsTemporary\" OR \"DefaultReviewDays\" IS NULL"));
        });

        modelBuilder.Entity<Person>(person =>
        {
            person.HasOne(p => p.Household).WithMany(h => h.Persons).HasForeignKey(p => p.HouseholdId).IsRequired();
            person.HasOne(p => p.MembershipStatus).WithMany().HasForeignKey(p => p.MembershipStatusId).IsRequired();
            person.HasOne(p => p.SourceSystem).WithMany().HasForeignKey(p => p.SourceSystemId).IsRequired();
            person.HasIndex(p => new { p.ChurchId, p.SourceSystemId, p.SourcePersonId }).IsUnique();
            person.HasIndex(p => p.HouseholdId);
        });

        modelBuilder.Entity<Circumstance>(circumstance =>
        {
            circumstance.HasOne(c => c.Person).WithMany().HasForeignKey(c => c.PersonId).IsRequired();
            circumstance.HasOne(c => c.CircumstanceType).WithMany().HasForeignKey(c => c.CircumstanceTypeId).IsRequired();
            circumstance.HasIndex(c => c.PersonId);
        });

        modelBuilder.Entity<Preference>(preference =>
        {
            preference.HasKey(p => p.PersonId);
            preference.HasOne(p => p.Person).WithOne().HasForeignKey<Preference>(p => p.PersonId).IsRequired();
            preference.HasOne(p => p.NamedCaregiver).WithMany().HasForeignKey(p => p.NamedCaregiverId).IsRequired(false);
            StoresEnum<Preference, PreferenceKind>(preference, nameof(Preference.Kind));
            preference.ToTable(t => t.HasCheckConstraint(
                "CK_Preferences_NamedCaregiverOnlyWithThatKind",
                $"(\"Kind\" = {(int)PreferenceKind.NamedCaregiver}) = (\"NamedCaregiverId\" IS NOT NULL)"));
        });

        modelBuilder.Entity<CustomFieldDefinition>(definition =>
        {
            StoresEnum<CustomFieldDefinition, CustomFieldDataType>(definition, nameof(CustomFieldDefinition.DataType));
        });

        modelBuilder.Entity<CustomFieldValue>(value =>
        {
            value.HasKey(v => new { v.PersonId, v.CustomFieldDefinitionId });
            value.HasOne(v => v.Person).WithMany().HasForeignKey(v => v.PersonId).IsRequired();
            value.HasOne(v => v.CustomFieldDefinition).WithMany().HasForeignKey(v => v.CustomFieldDefinitionId).IsRequired();
        });
    }
}
