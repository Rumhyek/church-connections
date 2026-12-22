using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// The privacy settings of one recordable field: a built-in field or a Custom field definition, exactly one. Which
/// Roles see it is the set of <see cref="FieldPrivacyRole"/> rows. Team Coordinator is a column here and not a Role.
/// </summary>
public class FieldPrivacy : IChurchScoped
{
    /// <summary>The row's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The built-in field, or <see langword="null"/> when the row is for a Custom field. Mirrored by a lookup table; see <see cref="BuiltInField"/>.</summary>
    public BuiltInField? BuiltInField { get; set; }

    /// <summary>The Custom field, or <see langword="null"/> when the row is for a built-in field.</summary>
    public int? CustomFieldDefinitionId { get; set; }

    /// <summary>The Custom field, or <see langword="null"/> when the row is for a built-in field.</summary>
    public CustomFieldDefinition? CustomFieldDefinition { get; set; }

    /// <summary>Whether the field may appear in print.</summary>
    public bool MayPrint { get; set; }

    /// <summary>
    /// Whether a Team's Coordinator sees the field for Persons on the Teams they coordinate, whatever their Role. On
    /// the row for <see cref="Abstractions.Settings.BuiltInField.SensitiveItems"/> it says whether a Coordinator sees
    /// Sensitive items in full.
    /// </summary>
    public bool TeamCoordinatorSees { get; set; }

    /// <summary>The Roles that may see the field.</summary>
    public List<FieldPrivacyRole> Roles { get; set; } = [];
}
