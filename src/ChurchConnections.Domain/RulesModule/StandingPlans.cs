namespace ChurchConnections.Domain.RulesModule;

/// <summary>A Household as the plan functions place it: its identifier and the text it sorts by.</summary>
/// <param name="Id">The Household.</param>
/// <param name="SortName">What puts Households in name order: the Household's name, then the first Person's first name. Compared without regard to case.</param>
public sealed record PlanHousehold(int Id, string SortName);

/// <summary>Who holds which Households on a Standing Team, as the plan functions read it.</summary>
/// <param name="CaregiverIds">The Team's Caregivers in Team order. The order breaks ties between equal loads.</param>
/// <param name="Held">The Households each Caregiver holds, in any order. A Caregiver who holds none may be missing.</param>
public sealed record StandingHolds(IReadOnlyList<int> CaregiverIds, IReadOnlyDictionary<int, IReadOnlyList<PlanHousehold>> Held)
{
    /// <summary>Gets how many Households a Caregiver holds.</summary>
    /// <param name="caregiverId">The Caregiver.</param>
    /// <returns>The count, zero for a Caregiver holding none.</returns>
    public int Count(int caregiverId) => Held.TryGetValue(caregiverId, out var held) ? held.Count : 0;
}

/// <summary>One Household moving from one Caregiver, or from none, to another.</summary>
/// <param name="HouseholdId">The Household.</param>
/// <param name="FromCaregiverId">Who holds it now, or <see langword="null"/> when nobody does.</param>
/// <param name="ToCaregiverId">Who would hold it.</param>
public sealed record PlannedMove(int HouseholdId, int? FromCaregiverId, int ToCaregiverId);

/// <summary>How many Households a Caregiver holds before a plan and after it.</summary>
/// <param name="CaregiverId">The Caregiver, or <see langword="null"/> for the Households that have no Caregiver yet.</param>
/// <param name="Before">The count now.</param>
/// <param name="After">The count if the plan were applied.</param>
public sealed record LoadChange(int? CaregiverId, int Before, int After);

/// <summary>A proposal that has saved nothing: the moves, and each Caregiver's count before and after.</summary>
/// <param name="Moves">The Households that move, in the order the plan placed them.</param>
/// <param name="Loads">A row for each Caregiver in Team order, then one for "no Caregiver yet" when the plan changes that count.</param>
public sealed record StandingPlan(IReadOnlyList<PlannedMove> Moves, IReadOnlyList<LoadChange> Loads);

/// <summary>A plan for taking Households from the largest loads, with the figures the Coordinator is shown beside the number to take.</summary>
/// <param name="EvenShare">How many the receiver would take to hold about the average.</param>
/// <param name="MostThatCanMove">The most that can move: everything the other Caregivers hold.</param>
/// <param name="Plan">The Households that would move, taking <see cref="EvenShare"/> unless a number was asked for.</param>
public sealed record TakePlan(int EvenShare, int MostThatCanMove, StandingPlan Plan);

/// <summary>
/// The proposals of the Households page for a Standing Team: who to suggest for a Household, how to give out the ones
/// waiting, how to spread a departing Caregiver's, and which to take for a Caregiver who is joining. Pure. The app
/// suggests and the Coordinator decides: nothing here saves, and nothing ranks or scores the Caregivers.
/// </summary>
/// <remarks>
/// Each step counts the Households as they stand once the earlier steps of the same plan are made, never as they stood at
/// the start, so one Caregiver does not receive them all. A tie between equal loads goes to the Caregiver first in the
/// Team's order. Households are worked through in name order. The Services (<c>Households</c> in Domain) load the data,
/// call these and add the names.
/// </remarks>
public static class StandingPlans
{
    /// <summary>
    /// Suggests who should hold one Household: the Caregiver holding the fewest, not counting the Household itself against
    /// the Caregiver who already holds it.
    /// </summary>
    /// <param name="holds">Who holds what.</param>
    /// <param name="currentCaregiverId">The Caregiver who holds the Household now, or <see langword="null"/> when nobody does.</param>
    /// <returns>The Caregiver, or <see langword="null"/> for a Team with no Caregivers.</returns>
    public static int? Suggest(StandingHolds holds, int? currentCaregiverId) =>
        holds.CaregiverIds.Count == 0
            ? null
            : Lightest(holds.CaregiverIds, id => holds.Count(id) - (id == currentCaregiverId ? 1 : 0));

    /// <summary>
    /// Plans the Households that have no Caregiver yet: in name order, each to whoever holds the fewest at that moment.
    /// </summary>
    /// <param name="holds">Who holds what.</param>
    /// <param name="waiting">The Households with no Caregiver yet, in any order.</param>
    /// <returns>The moves and each Caregiver's count before and after, with the waiting count last.</returns>
    public static StandingPlan GiveAll(StandingHolds holds, IReadOnlyList<PlanHousehold> waiting)
    {
        var running = holds.CaregiverIds.ToDictionary(id => id, holds.Count);
        var moves = new List<PlannedMove>();
        if (holds.CaregiverIds.Count > 0)
        {
            foreach (var household in InNameOrder(waiting))
            {
                var to = Lightest(holds.CaregiverIds, id => running[id]);
                running[to]++;
                moves.Add(new PlannedMove(household.Id, null, to));
            }
        }

        var loads = holds.CaregiverIds.Select(id => new LoadChange(id, holds.Count(id), running[id])).ToList();
        loads.Add(new LoadChange(null, waiting.Count, waiting.Count - moves.Count));
        return new StandingPlan(moves, loads);
    }

    /// <summary>
    /// Plans a Caregiver stepping down: their Households in name order, either all to one Caregiver or each to whoever of
    /// the others holds the fewest at that moment. The departing Caregiver receives nothing and ends at none.
    /// </summary>
    /// <param name="holds">Who holds what.</param>
    /// <param name="departingCaregiverId">The Caregiver stepping down.</param>
    /// <param name="toCaregiverId">The Caregiver who takes them all, or <see langword="null"/> to spread them among the others.</param>
    /// <returns>The moves and each Caregiver's count before and after. There is no row for Households with no Caregiver yet: none is involved.</returns>
    public static StandingPlan StepDown(StandingHolds holds, int departingCaregiverId, int? toCaregiverId)
    {
        var others = holds.CaregiverIds.Where(id => id != departingCaregiverId).ToList();
        var running = holds.CaregiverIds.ToDictionary(id => id, holds.Count);
        var moves = new List<PlannedMove>();
        if (others.Count > 0 || toCaregiverId is not null)
        {
            foreach (var household in InNameOrder(holds.Held.GetValueOrDefault(departingCaregiverId) ?? []))
            {
                var to = toCaregiverId ?? Lightest(others, id => running[id]);
                running[departingCaregiverId]--;
                running[to]++;
                moves.Add(new PlannedMove(household.Id, departingCaregiverId, to));
            }
        }

        return new StandingPlan(moves, LoadsOf(holds, running));
    }

    /// <summary>
    /// Gets how many Households a Caregiver should take to hold about the same as everyone: the shortfall against the
    /// average of the Households held, which is rounded, and never below zero.
    /// </summary>
    /// <param name="holds">Who holds what.</param>
    /// <param name="receiverId">The Caregiver who would receive.</param>
    /// <returns>The even share. Zero when the receiver already holds the average or more.</returns>
    public static int EvenShare(StandingHolds holds, int receiverId)
    {
        if (holds.CaregiverIds.Count == 0)
        {
            return 0;
        }

        var assigned = holds.CaregiverIds.Sum(holds.Count);
        var average = (int)Math.Round(assigned / (double)holds.CaregiverIds.Count, MidpointRounding.AwayFromZero);
        return Math.Max(0, average - holds.Count(receiverId));
    }

    /// <summary>Gets the most Households that can move to a Caregiver: everything the other Caregivers hold.</summary>
    /// <param name="holds">Who holds what.</param>
    /// <param name="receiverId">The Caregiver who would receive.</param>
    /// <returns>The count.</returns>
    public static int MostThatCanMove(StandingHolds holds, int receiverId) =>
        holds.CaregiverIds.Where(id => id != receiverId).Sum(holds.Count);

    /// <summary>
    /// Plans moving a number of Households to one receiver, one at a time from whoever then holds the most, the Team's
    /// order breaking a tie, each donor giving in name order. It stops at the number or when the donors have none left,
    /// and never takes from the receiver.
    /// </summary>
    /// <param name="holds">Who holds what.</param>
    /// <param name="receiverId">The Caregiver who would receive.</param>
    /// <param name="count">How many to take, or <see langword="null"/> for the even share.</param>
    /// <returns>The even share, the most that can move, and the plan.</returns>
    public static TakePlan Take(StandingHolds holds, int receiverId, int? count)
    {
        var evenShare = EvenShare(holds, receiverId);
        var wanted = count ?? evenShare;
        var donors = holds.CaregiverIds.Where(id => id != receiverId).ToList();
        var running = holds.CaregiverIds.ToDictionary(id => id, holds.Count);
        var pools = donors.ToDictionary(id => id, id => new Queue<PlanHousehold>(InNameOrder(holds.Held.GetValueOrDefault(id) ?? [])));
        var moves = new List<PlannedMove>();
        for (var taken = 0; taken < wanted; taken++)
        {
            var open = donors.Where(id => pools[id].Count > 0).ToList();
            if (open.Count == 0)
            {
                break;
            }

            var from = open.OrderByDescending(id => running[id]).First();
            moves.Add(new PlannedMove(pools[from].Dequeue().Id, from, receiverId));
            running[from]--;
            running[receiverId]++;
        }

        return new TakePlan(evenShare, MostThatCanMove(holds, receiverId), new StandingPlan(moves, LoadsOf(holds, running)));
    }

    private static List<LoadChange> LoadsOf(StandingHolds holds, Dictionary<int, int> running) =>
        holds.CaregiverIds.Select(id => new LoadChange(id, holds.Count(id), running[id])).ToList();

    private static int Lightest(IEnumerable<int> caregiverIds, Func<int, int> load) => caregiverIds.OrderBy(load).First();

    private static IEnumerable<PlanHousehold> InNameOrder(IEnumerable<PlanHousehold> households) =>
        households.OrderBy(h => h.SortName, StringComparer.OrdinalIgnoreCase).ThenBy(h => h.Id);
}
