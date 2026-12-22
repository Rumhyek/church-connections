namespace ChurchConnections.Abstractions.Settings;

/// <summary>The one line the section list shows for a section: where that section stands.</summary>
/// <param name="Section">The section.</param>
/// <param name="Text">The line, for example "7 Rules across 3 Teams; 2 Uncovered", or <see langword="null"/> when no line has been supplied for the section yet.</param>
/// <param name="IsWarning">Whether the line is a warning, so the page draws a warning mark as well as the words.</param>
public sealed record SettingsSectionSummary(SettingsSection Section, string? Text, bool IsWarning);
