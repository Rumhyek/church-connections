namespace ChurchConnections.Abstractions.Shell;

/// <summary>
/// What the shell needs to know about the person using the application.
/// </summary>
/// <param name="CanSeeInsights">Whether the person's Role holds See Insights, so the Insights choice is shown under Plan.</param>
/// <param name="CanSeeSettings">Whether the person may open Settings, so the Settings link is shown. Only an Admin may.</param>
/// <remarks>
/// The sign-in issue widens this record. The shell reads only the members above and does not change when it does.
/// </remarks>
public sealed record CurrentUser(bool CanSeeInsights, bool CanSeeSettings);
