using ChurchConnections.Abstractions.LogConnection;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>
/// Which Needs are open. A Need closes in two ways only: a completed Connection is logged from it, or its Team's
/// Coordinator or an Admin closes it by hand. The module never matches a Need against other Connections, so a completed
/// Connection with the same Person and Reason, logged any other way, leaves it open.
/// </summary>
public static class CareNeeds
{
    /// <summary>Gets the Needs that are open on a day.</summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <returns>The open Needs, in identifier order. A Need is open once raised, unless closed by hand or a completed Connection that is not deleted names it. Nothing is written to reopen one: it is open because no completed Connection now names it.</returns>
    public static IReadOnlyList<NeedInput> OpenNeeds(CareSnapshot snapshot, DateOnly today)
    {
        var closingNeedIds = snapshot.Connections
            .Where(c => c.Outcome == Outcome.Completed && !c.IsDeleted && c.NeedId is not null && c.Date <= today)
            .Select(c => c.NeedId!.Value)
            .ToHashSet();
        return snapshot.Needs
            .Where(n => n.RaisedOn <= today && !(n.ClosedOn is { } closed && closed <= today) && !closingNeedIds.Contains(n.Id))
            .OrderBy(n => n.Id)
            .ToList();
    }
}
