using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>
/// Says what a saved Connection did, for the confirmation: which Teams' lists now show a row done, and whether a Need is
/// open again. It reads the church afresh through the rules module, so it describes what the next read will show.
/// </summary>
/// <remarks>Implemented by <see cref="DescribeSavedConnectionProcessor"/>. Used by <see cref="LogConnectionService"/> and <see cref="ChangeConnectionService"/>.</remarks>
public interface IDescribeSavedConnectionProcessor
{
    /// <summary>Describes a saved Connection.</summary>
    /// <param name="connectionId">The saved Connection.</param>
    /// <param name="closedNeedId">The Need the Connection closed, as worked out by the caller.</param>
    /// <param name="needThatMayHaveReopened">A Need that the Connection closed until this change, or <see langword="null"/>. It is reported as reopened if it is open now.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The description.</returns>
    Task<SavedConnection> DescribeAsync(int connectionId, int? closedNeedId, int? needThatMayHaveReopened, CancellationToken cancellationToken = default);

    /// <summary>Says whether a Need is open now.</summary>
    /// <param name="needId">The Need.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns><see langword="true"/> if no completed Connection logged from it remains and it was not closed by hand.</returns>
    Task<bool> IsNeedOpenAsync(int needId, CancellationToken cancellationToken = default);
}

/// <summary>Describes a saved Connection. See <see cref="IDescribeSavedConnectionProcessor"/>.</summary>
/// <param name="load">Loads the church's data for the rules module.</param>
/// <param name="contexts">Makes the context that reads Team names.</param>
/// <param name="apply">Says which day is today.</param>
public sealed class DescribeSavedConnectionProcessor(
    ILoadCareSnapshotProcessor load,
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IApplyConnectionDetailsProcessor apply) : IDescribeSavedConnectionProcessor
{
    /// <inheritdoc />
    public async Task<SavedConnection> DescribeAsync(int connectionId, int? closedNeedId, int? needThatMayHaveReopened, CancellationToken cancellationToken = default)
    {
        var today = apply.Today();
        var care = await load.LoadAsync(cancellationToken);
        var snapshot = care.Snapshot;
        var connection = snapshot.Connections.Single(c => c.Id == connectionId);

        // A Team's list shows a row done when the Connection counts toward the row's Rule and the row is Current now.
        var doneTeamIds = new List<int>();
        if (connection.Outcome == Abstractions.LogConnection.Outcome.Completed)
        {
            var rules = snapshot.Rules.ToDictionary(r => r.Id);
            foreach (var state in RuleStates.GetStates(snapshot, care.FineTuning, today).Where(s => s.State == CareState.Current))
            {
                var counts = RuleStates.CountingConnections(snapshot, rules[state.RuleId], state.Subject, today).Any(c => c.Id == connectionId);
                if (counts && !doneTeamIds.Contains(rules[state.RuleId].TeamId))
                {
                    doneTeamIds.Add(rules[state.RuleId].TeamId);
                }
            }
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var names = await context.Teams.IncludingDeleted().ToDictionaryAsync(t => t.Id, t => t.Name, cancellationToken);
        return new SavedConnection(
            connectionId,
            connection.TeamId,
            names[connection.TeamId],
            doneTeamIds.Order().Select(id => new SatisfiedTeam(id, names[id])).ToList(),
            closedNeedId,
            needThatMayHaveReopened is { } need && CareNeeds.OpenNeeds(snapshot, today).Any(n => n.Id == need) ? need : null);
    }

    /// <inheritdoc />
    public async Task<bool> IsNeedOpenAsync(int needId, CancellationToken cancellationToken = default)
    {
        var care = await load.LoadAsync(cancellationToken);
        return CareNeeds.OpenNeeds(care.Snapshot, apply.Today()).Any(n => n.Id == needId);
    }
}
