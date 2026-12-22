namespace ChurchConnections.Web.Client.Shell;

/// <summary>
/// One step of the trail under the bar, for example "Plan", "Care list" or a Team's name.
/// </summary>
/// <param name="Text">The words shown.</param>
/// <param name="Href">Where the step leads, or <see langword="null"/> for plain text.</param>
/// <remarks>
/// <see cref="ShellNavigation.BuildTrail"/> makes the steps. A page adds its own steps, such as a Team's name, through
/// <see cref="PageTrailState"/>.
/// </remarks>
public sealed record TrailStep(string Text, string? Href);
