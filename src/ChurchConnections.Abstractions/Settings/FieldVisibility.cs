namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// What a layout may draw for the current Login, in one context, for one Person or in general. A convenience for
/// layout, for example whether to offer the faces. The control is the redaction applied where data is read, not this.
/// </summary>
/// <param name="Context">Whether the answer is for the screen or for print.</param>
/// <param name="NotesEnabled">Whether the church has notes on. While off, no note is accepted or returned.</param>
/// <param name="Note">Whether a note may be shown. False whenever <paramref name="NotesEnabled"/> is.</param>
/// <param name="Mood">Whether Mood may be shown.</param>
/// <param name="Reason">Whether a Reason may be shown.</param>
/// <param name="Circumstance">Whether a Circumstance may be shown.</param>
/// <param name="SensitiveInFull">Whether Sensitive Reasons and Circumstances are shown in full and not by their neutral label.</param>
/// <param name="VisibleCustomFieldIds">The Custom fields that may be shown.</param>
public sealed record FieldVisibility(
    FieldContext Context,
    bool NotesEnabled,
    bool Note,
    bool Mood,
    bool Reason,
    bool Circumstance,
    bool SensitiveInFull,
    IReadOnlyList<int> VisibleCustomFieldIds);
