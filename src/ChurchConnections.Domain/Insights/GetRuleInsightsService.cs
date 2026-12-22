using ChurchConnections.Abstractions.Insights;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Insights;

/// <summary>
/// Gets the Insights of one Rule. Who a Rule covers, which Connections count and how each is grouped come from the rules
/// module (<see cref="RulesModule.RuleCoverage"/>, <see cref="RulesModule.InsightsGroupings"/>); this Service adds the
/// Mood faces, applies the minimum, composes the sentences and reads the saved Coverage counts. See <see cref="IGetRuleInsightsService"/>.
/// </summary>
/// <param name="authorize">Asks whether the current Login holds See Insights.</param>
/// <param name="worlds">Loads the Rules, names and the snapshot.</param>
/// <param name="timelineLength">Reads the Timeline length from Settings.</param>
/// <param name="contexts">Makes the context that reads Mood, anchors, the Timeline length and the saved counts.</param>
public sealed class GetRuleInsightsService(
    IAuthorizeActionProcessor authorize,
    ILoadRuleWorldProcessor worlds,
    IGetTimelineLengthService timelineLength,
    IDbContextFactory<ChurchConnectionsContext> contexts) : IGetRuleInsightsService
{
    /// <inheritdoc />
    public async Task<RuleInsights?> GetAsync(int ruleId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireAsync(Permission.SeeInsights, cancellationToken);
        var world = await worlds.LoadAsync(cancellationToken);
        var saved = world.SavedRules.FirstOrDefault(r => r.Draft.Id == ruleId && !r.IsRetired);
        var input = world.Care.Snapshot.Rules.FirstOrDefault(r => r.Id == ruleId);
        if (saved is null || input is null)
        {
            return null;
        }

        var fineTuning = world.Care.FineTuning;
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var timelineMonths = await timelineLength.GetAsync(cancellationToken);
        var anchors = await context.MoodAnchors.AsNoTracking().OrderBy(a => a.Face).Select(a => a.Phrase).ToListAsync(cancellationToken);
        var faces = await context.Connections.AsNoTracking()
            .Where(c => c.ArrivalFace != null && c.DepartureFace != null)
            .Select(c => new { c.Id, Arrival = c.ArrivalFace!.Value, Departure = c.DepartureFace!.Value })
            .ToDictionaryAsync(c => c.Id, c => new MoodFaces(c.Arrival, c.Departure), cancellationToken);

        var months = InsightsGroups.Months(world.Today, timelineMonths);
        var entries = InsightsEntries.For(world.Care.Snapshot, fineTuning, input, faces, world.Today, months[0].Start);
        var continuity = InsightsGroups.Continuity(entries, fineTuning, months);
        var interval = InsightsGroups.Interval(entries, fineTuning, months);

        var first = months[0].Start;
        var counts = await context.RuleCoverageCounts.AsNoTracking().Where(c => c.RuleId == ruleId && c.Month >= first).ToListAsync(cancellationToken);
        var uncovered = await context.UncoveredCounts.AsNoTracking().Where(c => c.Month >= first).ToListAsync(cancellationToken);
        var coverage = months.Select(m =>
        {
            var count = counts.FirstOrDefault(c => c.Month == m.Start);
            return new CoverageMonth(
                m.Start,
                count is { CoveredCount: > 0 } ? (int)Math.Round(100.0 * count.CurrentCount / count.CoveredCount, MidpointRounding.AwayFromZero) : null,
                uncovered.FirstOrDefault(u => u.Month == m.Start)?.Count);
        }).ToList();

        var sentence = RuleSentences.Compose(saved.Draft, world.Lookups);
        var team = world.Lookups.Teams.First(t => t.Id == saved.Draft.TeamId);
        return new RuleInsights(
            ruleId, saved.Draft.Name, $"{sentence.Text} {sentence.ReasonText}", team.Name, AskedPattern(saved.Draft.Continuity),
            fineTuning.InsightsMinimumConnectionsWithMood, fineTuning.InsightsLittleLatePercent, fineTuning.ContinuityWindowConnections,
            anchors, months, continuity, interval, InsightsGroups.ScaleOf(continuity.Concat(interval)),
            InsightsSentences.Lift(continuity), InsightsSentences.Trend(continuity, months.Count, anchors),
            InsightsSentences.Lift(interval), InsightsSentences.Trend(interval, months.Count, anchors),
            coverage, InsightsSentences.CoveragePercent(coverage, counts.Select(c => c.Month).ToHashSet()), InsightsSentences.Uncovered(coverage));
    }

    private static InsightsPattern? AskedPattern(Continuity continuity) => continuity switch
    {
        Continuity.SameCaregiver => InsightsPattern.SameCaregiver,
        Continuity.SmallSet => InsightsPattern.SmallSet,
        Continuity.Rotate => InsightsPattern.Rotating,
        _ => null,
    };
}
