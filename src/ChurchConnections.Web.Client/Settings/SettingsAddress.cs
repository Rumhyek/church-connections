using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Web.Client.Settings;

/// <summary>
/// The addresses inside Settings, so another page can link straight to a section or to one Rule (Insights links to the
/// Rule it is showing). The form is <c>/settings?section=rules&amp;rule=2</c>; the browser's Back button works because
/// each section and each Rule is its own address.
/// </summary>
public static class SettingsAddress
{
    /// <summary>The address of Settings with no section named: Rules on a large screen, the list of sections on a phone.</summary>
    public const string Home = "/settings";

    /// <summary>The query name that holds a section's key.</summary>
    public const string SectionParameter = "section";

    /// <summary>The query name that holds a Rule's identifier, or <see cref="NewRuleKey"/>.</summary>
    public const string RuleParameter = "rule";

    /// <summary>The value of <see cref="RuleParameter"/> that opens the editor on a new Rule.</summary>
    public const string NewRuleKey = "new";

    /// <summary>Gets the address of a section.</summary>
    /// <param name="section">The section.</param>
    /// <returns>For example <c>/settings?section=teams</c>.</returns>
    public static string ForSection(SettingsSection section) =>
        $"{Home}?{SectionParameter}={SettingsSections.All.First(e => e.Section == section).Key}";

    /// <summary>Gets the address that opens Settings on one Rule, with its editor open. An address naming a Rule that no longer exists opens the Rules list.</summary>
    /// <param name="ruleId">The Rule's identifier.</param>
    /// <returns>For example <c>/settings?section=rules&amp;rule=2</c>.</returns>
    public static string ForRule(int ruleId) => $"{ForSection(SettingsSection.Rules)}&{RuleParameter}={ruleId}";

    /// <summary>Gets the address that opens the Rules section on a new Rule.</summary>
    /// <returns>The address.</returns>
    public static string ForNewRule() => $"{ForSection(SettingsSection.Rules)}&{RuleParameter}={NewRuleKey}";
}
