using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.People;

/// <summary>A kind of Circumstance, for example home bound. A configurable list.</summary>
public class CircumstanceType : IChurchScoped, Settings.IConfiguredWord
{
    /// <summary>The type's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The type's name.</summary>
    public required string Name { get; set; }

    /// <summary>Whether a Circumstance of this type is temporary and so carries a review date. Otherwise it is ongoing.</summary>
    public bool IsTemporary { get; set; }

    /// <summary>The days from the start to the review date for a new temporary Circumstance, or <see langword="null"/> for an ongoing type.</summary>
    public int? DefaultReviewDays { get; set; }

    /// <summary>Whether a Role without access sees a neutral label in place of this type's name.</summary>
    public bool IsSensitive { get; set; }

    /// <summary>The place of the type in pickers, lowest first.</summary>
    public int SortOrder { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }
}
