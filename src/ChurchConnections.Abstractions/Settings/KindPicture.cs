namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// The fixed set of pictures a Kind's mark can show. An Admin chooses one when adding a Kind. A picture added to this
/// set is added to docs/design.md first and needs a drawing in the <c>KindMark</c> component of the Web.Client project.
/// </summary>
/// <remarks>
/// The data model mirrors this enum with a seeded lookup table, and a Kind refers to it by foreign key.
/// </remarks>
public enum KindPicture
{
    /// <summary>A house. Used by the starting Kind Visit.</summary>
    House = 1,

    /// <summary>A telephone handset. Used by the starting Kind Call.</summary>
    Phone = 2,

    /// <summary>An envelope. Used by the starting Kind Card.</summary>
    Envelope = 3,

    /// <summary>A speech bubble. Used by the starting Kind Message.</summary>
    SpeechBubble = 4,
}
