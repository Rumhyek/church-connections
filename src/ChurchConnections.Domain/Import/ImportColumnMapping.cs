using ChurchConnections.Abstractions.Import;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;

namespace ChurchConnections.Domain.Import;

/// <summary>What one column of the Source system's export maps to, remembered so the next Import is quicker.</summary>
public class ImportColumnMapping : IChurchScoped
{
    /// <summary>The mapping's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Source system.</summary>
    public int SourceSystemId { get; set; }

    /// <summary>The Source system.</summary>
    public SourceSystem? SourceSystem { get; set; }

    /// <summary>The export's column name. One mapping per Source system and column.</summary>
    public required string ColumnName { get; set; }

    /// <summary>The standard field the column maps to. At most one of this and <see cref="CustomFieldDefinitionId"/> is set; with neither, the column is not brought in. Mirrored by a lookup table; see <see cref="StandardImportField"/>.</summary>
    public StandardImportField? StandardField { get; set; }

    /// <summary>The Custom field the column maps to.</summary>
    public int? CustomFieldDefinitionId { get; set; }

    /// <summary>The Custom field the column maps to.</summary>
    public CustomFieldDefinition? CustomFieldDefinition { get; set; }
}
