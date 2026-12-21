using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.People;

/// <summary>
/// A column of the Source system that is not a standard field, kept so nothing useful in the export is thrown away.
/// Its privacy settings are a <see cref="ChurchConnections.Domain.Settings.FieldPrivacy"/> row that refers to it.
/// </summary>
public class CustomFieldDefinition : IChurchScoped, ISoftDeletable
{
    /// <summary>The definition's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The name shown for the field.</summary>
    public required string Name { get; set; }

    /// <summary>What kind of value the field holds. Mirrored by a lookup table; see <see cref="CustomFieldDataType"/>.</summary>
    public CustomFieldDataType DataType { get; set; }

    /// <summary>The Source system column the field came from.</summary>
    public string? SourceColumnName { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }
}
