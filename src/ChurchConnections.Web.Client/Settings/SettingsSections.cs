using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Web.Client.Settings;

/// <summary>One entry of the Settings section list: how the section is named, addressed and drawn.</summary>
/// <param name="Section">The section.</param>
/// <param name="Key">The value of the <c>section</c> part of the address, for example <c>rules</c>.</param>
/// <param name="Label">The name shown in the list and as the section's heading.</param>
/// <param name="Component">
/// The component that draws the section, or <see langword="null"/> while the section is not built: the frame then shows
/// its name, no summary and a plain placeholder. The component takes no parameters; it reads the
/// <see cref="SettingsFrameContext"/> the frame cascades.
/// </param>
public sealed record SettingsSectionEntry(SettingsSection Section, string Key, string Label, Type? Component);

/// <summary>
/// The nine Settings sections, in the fixed order the list shows them. <b>To add a section's page, replace its
/// <see langword="null"/> below with <c>typeof(YourSection)</c>.</b> That is the whole change to the frame. The section's
/// one-line summary is a separate Domain Processor (see <c>IGetSettingsSectionSummaryProcessor</c>).
/// </summary>
/// <remarks>
/// The entries are one to a block with blank lines between them, so tickets that each change one entry merge without conflict.
/// The frame that draws the list is <c>SettingsFrame</c>; the addresses are made by <see cref="SettingsAddress"/>.
/// </remarks>
public static class SettingsSections
{
    /// <summary>Every section, in list order.</summary>
    public static IReadOnlyList<SettingsSectionEntry> All { get; } =
    [
        new(SettingsSection.Rules, "rules", "Rules", typeof(RulesSection)),

        new(SettingsSection.Teams, "teams", "Teams", typeof(TeamsSection)),

        new(SettingsSection.Lists, "lists", "Lists", typeof(ListsSection)),

        new(SettingsSection.Mood, "mood", "Mood", typeof(MoodSection)),

        new(SettingsSection.TimelineLength, "timeline", "Timeline length", typeof(TimelineLengthSection)),

        new(SettingsSection.Privacy, "privacy", "Privacy", typeof(PrivacySection)),

        new(SettingsSection.LoginsAndRoles, "logins", "Logins and Roles", typeof(LoginsAndRolesSection)),

        new(SettingsSection.Import, "import", "Import", typeof(ImportSection)),

        new(SettingsSection.FineTuning, "fine-tuning", "Fine tuning", typeof(FineTuningSection)),
    ];

    /// <summary>Finds the section a <c>section</c> address value names.</summary>
    /// <param name="key">The value, in any case, or <see langword="null"/>.</param>
    /// <returns>The entry, or <see langword="null"/> when the value is empty or names no section.</returns>
    public static SettingsSectionEntry? Find(string? key)
    {
        var wanted = key?.Trim();
        return wanted is { Length: > 0 } ? All.FirstOrDefault(e => string.Equals(e.Key, wanted, StringComparison.OrdinalIgnoreCase)) : null;
    }
}
