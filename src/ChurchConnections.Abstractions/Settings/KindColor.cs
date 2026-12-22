namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// The fixed set of colors a Kind's mark can use. Every color is kept apart from the three state colors, so a Call
/// never reads as Current. A color added to this set is added to docs/design.md and docs/design/theme.css first.
/// </summary>
/// <remarks>
/// The data model mirrors this enum with a seeded lookup table, and a Kind refers to it by foreign key. Each value
/// is drawn with the theme token named in its summary.
/// </remarks>
public enum KindColor
{
    /// <summary>Indigo, the token <c>--color-kind-visit</c>. Used by the starting Kind Visit.</summary>
    Indigo = 1,

    /// <summary>Blue, the token <c>--color-kind-call</c>. Used by the starting Kind Call.</summary>
    Blue = 2,

    /// <summary>Rust, the token <c>--color-kind-card</c>. Used by the starting Kind Card.</summary>
    Rust = 3,

    /// <summary>Olive, the token <c>--color-kind-message</c>. Used by the starting Kind Message.</summary>
    Olive = 4,
}
