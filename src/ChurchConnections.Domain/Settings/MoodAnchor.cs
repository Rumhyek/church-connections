using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Settings;

/// <summary>The short fixed phrase attached to one of the five Mood faces. Five rows per church, which an Admin may reword.</summary>
public class MoodAnchor : IChurchScoped
{
    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The face, from 1 (the lowest) to 5 (the highest).</summary>
    public int Face { get; set; }

    /// <summary>The phrase.</summary>
    public required string Phrase { get; set; }
}
