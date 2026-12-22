using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Settings;

/// <summary>Why a Connection was made: elder visit, We Care, hospital and so on. A configurable list.</summary>
public class Reason : IChurchScoped, IConfiguredWord
{
    /// <summary>The Reason's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Reason's name.</summary>
    public required string Name { get; set; }

    /// <summary>Whether a Role without access sees a neutral label in place of this Reason's name.</summary>
    public bool IsSensitive { get; set; }

    /// <summary>The place of the Reason in pickers, lowest first.</summary>
    public int SortOrder { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }
}
