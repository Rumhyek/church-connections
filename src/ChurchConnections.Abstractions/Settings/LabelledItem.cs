namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// A Reason or a Circumstance type as a read Service hands it to a page: either the real item, or the neutral label that
/// replaces a Sensitive item for someone without access.
/// </summary>
/// <param name="Id">The item's identifier, or <see langword="null"/> for a replacement, so nothing downstream can look the real item up.</param>
/// <param name="Label">The item's name, or the neutral label for a replacement.</param>
/// <param name="IsReplacement">Whether this is the neutral label standing in for a Sensitive item. A page may draw it as a plain, unlinked word.</param>
public sealed record LabelledItem(int? Id, string Label, bool IsReplacement)
{
    /// <summary>The one fixed neutral label that replaces a Sensitive Reason or Circumstance.</summary>
    public const string NeutralLabel = "care need";

    /// <summary>The replacement for a Sensitive item.</summary>
    public static LabelledItem Replacement { get; } = new(null, NeutralLabel, true);
}
