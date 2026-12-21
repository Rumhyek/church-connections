using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Abstractions.Timelines;

/// <summary>
/// One Connection as a Timeline draws it: a round badge with a picture of its Kind.
/// </summary>
/// <param name="ConnectionId">The Connection's identifier. A Timeline hands it back when the mark is selected.</param>
/// <param name="Date">The day the Connection happened.</param>
/// <param name="KindPicture">The picture chosen for the Connection's Kind.</param>
/// <param name="KindColor">The color chosen for the Connection's Kind.</param>
/// <param name="KindName">The Kind's name, read aloud by assistive technology. It is never drawn on the mark.</param>
/// <param name="Outcome">What came of the Connection.</param>
/// <param name="CaregiverName">The Caregiver's display name, read aloud by assistive technology. It is never drawn on the mark.</param>
/// <param name="MoodRecorded">
/// Whether Mood was recorded for the Connection. The Service that builds the row leaves this <see langword="false"/>
/// for anyone not allowed to see Mood. The chart makes no privacy decision itself and draws a small dot when it is
/// <see langword="true"/>.
/// </param>
public sealed record TimelineMark(
    int ConnectionId,
    DateOnly Date,
    KindPicture KindPicture,
    KindColor KindColor,
    string KindName,
    Outcome Outcome,
    string CaregiverName,
    bool MoodRecorded);
