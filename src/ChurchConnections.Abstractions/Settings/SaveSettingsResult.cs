namespace ChurchConnections.Abstractions.Settings;

/// <summary>The outcome of saving the Mood, Timeline length or Privacy section.</summary>
/// <param name="Problems">Plain sentences the form shows, one for each reason nothing was saved. Empty when it was saved.</param>
public sealed record SaveSettingsResult(IReadOnlyList<string> Problems)
{
    /// <summary>Whether the settings were saved.</summary>
    public bool IsSaved => Problems.Count == 0;
}
