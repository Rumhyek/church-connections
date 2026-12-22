namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// The nine sections of Settings, in the fixed order the section list shows them. The order of the values is the order
/// of the list: Fine tuning is last because it holds the values changed least.
/// </summary>
/// <remarks>
/// The list in the page is built from this enum by <c>SettingsSections</c> in Web.Client, which gives each section its
/// address and name. The one-line summary of each is returned by <see cref="IGetSettingsSummaryService"/>.
/// </remarks>
public enum SettingsSection
{
    /// <summary>The Rules and their editor.</summary>
    Rules = 1,

    /// <summary>Teams, their Team type, Caregivers and Coordinator.</summary>
    Teams = 2,

    /// <summary>Kinds, Reasons, Membership statuses and Circumstance types.</summary>
    Lists = 3,

    /// <summary>The Mood anchor wording and which Kinds offer Mood.</summary>
    Mood = 4,

    /// <summary>How many months a Timeline shows.</summary>
    TimelineLength = 5,

    /// <summary>Per-field privacy.</summary>
    Privacy = 6,

    /// <summary>Logins and Roles.</summary>
    LoginsAndRoles = 7,

    /// <summary>Import.</summary>
    Import = 8,

    /// <summary>The church-wide values behind the lists and Insights.</summary>
    FineTuning = 9,
}
