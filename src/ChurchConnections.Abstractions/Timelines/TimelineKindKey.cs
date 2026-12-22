using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Abstractions.Timelines;

/// <summary>One Kind the church has, as the key of the Timelines page draws it.</summary>
/// <param name="Name">The Kind's name.</param>
/// <param name="Picture">The picture chosen for the Kind.</param>
/// <param name="Color">The color chosen for the Kind.</param>
public sealed record TimelineKindKey(string Name, KindPicture Picture, KindColor Color);
