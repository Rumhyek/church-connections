using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// The line for the Rules section: how many Rules across how many Teams, and, as a warning, how many Persons are
/// Uncovered ("7 Rules across 3 Teams; 2 Uncovered").
/// </summary>
/// <param name="worlds">Loads the Rules and the snapshot.</param>
public sealed class GetRulesSectionSummaryProcessor(ILoadRuleWorldProcessor worlds) : IGetSettingsSectionSummaryProcessor
{
    /// <inheritdoc />
    public SettingsSection Section => SettingsSection.Rules;

    /// <inheritdoc />
    public async Task<SettingsSectionSummary> GetAsync(CancellationToken cancellationToken = default)
    {
        var world = await worlds.LoadAsync(cancellationToken);
        var rules = world.Care.Snapshot.Rules;
        var uncovered = RuleCoverage.Uncovered(world.Care.Snapshot, world.Today).Count;

        var text = $"{Count(rules.Count, "Rule", "Rules")} across {Count(rules.Select(r => r.TeamId).Distinct().Count(), "Team", "Teams")}";
        return uncovered > 0
            ? new SettingsSectionSummary(Section, $"{text}; {uncovered} Uncovered", true)
            : new SettingsSectionSummary(Section, text, false);
    }

    private static string Count(int n, string one, string many) => n == 1 ? $"1 {one}" : $"{n} {many}";
}
