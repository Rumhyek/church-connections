using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Tests.RulesModule;

/// <summary>
/// The plan functions of the Households page: the Suggestion for one Household, giving out the waiting ones, a Caregiver
/// stepping down, the even share and taking from the largest loads. Pure, so no database.
/// </summary>
public class StandingPlansTests
{
    private int nextHousehold = 1;

    /// <summary>Households named by the given sort names, with consecutive identifiers.</summary>
    private List<PlanHousehold> Households(params string[] names) => names.Select(n => new PlanHousehold(nextHousehold++, n)).ToList();

    /// <summary>A Team of Caregivers 1, 2 and 3 in that order, each holding the given number of invented Households named "c1-1", "c1-2" and so on.</summary>
    private StandingHolds Holding(params int[] counts)
    {
        var held = new Dictionary<int, IReadOnlyList<PlanHousehold>>();
        for (var i = 0; i < counts.Length; i++)
        {
            held[i + 1] = Households(Enumerable.Range(1, counts[i]).Select(n => $"c{i + 1}-{n:D2}").ToArray());
        }

        return new StandingHolds(Enumerable.Range(1, counts.Length).ToList(), held);
    }

    private static int[] After(StandingPlan plan) => plan.Loads.Where(l => l.CaregiverId is not null).Select(l => l.After).ToArray();

    // ---- The Suggestion for one Household ----

    [Fact]
    public void The_Suggestion_is_the_Caregiver_holding_the_fewest()
    {
        Assert.Equal(2, StandingPlans.Suggest(Holding(5, 2, 7), currentCaregiverId: null));
    }

    [Fact]
    public void A_tie_goes_to_the_Caregiver_first_in_Team_order()
    {
        Assert.Equal(2, StandingPlans.Suggest(Holding(4, 3, 3), currentCaregiverId: null));
    }

    [Fact]
    public void A_Household_already_held_does_not_count_against_the_Caregiver_holding_it()
    {
        // Caregiver 1 holds 3 and Caregiver 2 holds 3, and 2 holds this Household: without it 2 holds 2, the fewest.
        Assert.Equal(2, StandingPlans.Suggest(Holding(3, 3, 5), currentCaregiverId: 2));
        // Without that rule the tie would have gone to 1.
        Assert.Equal(1, StandingPlans.Suggest(Holding(3, 3, 5), currentCaregiverId: null));
    }

    [Fact]
    public void A_Team_with_no_Caregivers_has_no_Suggestion()
    {
        Assert.Null(StandingPlans.Suggest(new StandingHolds([], new Dictionary<int, IReadOnlyList<PlanHousehold>>()), currentCaregiverId: null));
    }

    // ---- Giving out the waiting Households ----

    [Fact]
    public void Each_waiting_Household_goes_to_whoever_is_lightest_at_that_moment_not_at_the_start()
    {
        var holds = Holding(3, 0, 0);
        var waiting = Households("Adams", "Brook");

        var plan = StandingPlans.GiveAll(holds, waiting);

        // Both go to the emptier two, one each: the running counts, not the starting ones, decide the second.
        Assert.Equal([(waiting[0].Id, 2), (waiting[1].Id, 3)], plan.Moves.Select(m => (m.HouseholdId, m.ToCaregiverId)).ToArray());
        Assert.All(plan.Moves, m => Assert.Null(m.FromCaregiverId));
    }

    [Fact]
    public void Giving_out_to_loads_that_began_even_ends_within_one_of_each_other()
    {
        var plan = StandingPlans.GiveAll(Holding(2, 2, 2), Households("A", "B", "C", "D", "E"));

        var after = After(plan);
        Assert.Equal(11, after.Sum());
        Assert.InRange(after.Max() - after.Min(), 0, 1);
    }

    [Fact]
    public void Waiting_Households_are_given_out_in_name_order()
    {
        var waiting = Households("Zane", "Adams", "Marlowe");

        var plan = StandingPlans.GiveAll(Holding(0, 0, 0), waiting);

        Assert.Equal([waiting[1].Id, waiting[2].Id, waiting[0].Id], plan.Moves.Select(m => m.HouseholdId).ToArray());
    }

    [Fact]
    public void Giving_out_reports_each_Caregivers_count_before_and_after_and_the_waiting_count_falling_to_zero()
    {
        var plan = StandingPlans.GiveAll(Holding(4, 1, 1), Households("A", "B", "C"));

        Assert.Equal([(1, 4, 4), (2, 1, 3), (3, 1, 2)], plan.Loads.Where(l => l.CaregiverId is not null).Select(l => (l.CaregiverId!.Value, l.Before, l.After)).ToArray());
        var waiting = Assert.Single(plan.Loads, l => l.CaregiverId is null);
        Assert.Equal((3, 0), (waiting.Before, waiting.After));
        Assert.Equal(plan.Loads.Select(l => l.CaregiverId).ToArray(), [1, 2, 3, null]);
    }

    [Fact]
    public void Nothing_is_planned_when_nobody_waits()
    {
        var plan = StandingPlans.GiveAll(Holding(1, 2, 3), []);

        Assert.Empty(plan.Moves);
        Assert.Equal([1, 2, 3], After(plan));
    }

    // ---- A Caregiver stepping down ----

    [Fact]
    public void Spreading_a_departing_Caregivers_Households_leaves_them_with_none_and_gives_them_nothing()
    {
        var plan = StandingPlans.StepDown(Holding(6, 2, 2), departingCaregiverId: 1, toCaregiverId: null);

        Assert.Equal(6, plan.Moves.Count);
        Assert.All(plan.Moves, m => Assert.Equal(1, m.FromCaregiverId));
        Assert.DoesNotContain(plan.Moves, m => m.ToCaregiverId == 1);
        Assert.Equal([0, 5, 5], After(plan));
    }

    [Fact]
    public void Spreading_counts_as_it_goes_so_each_Household_goes_to_whoever_then_holds_the_fewest()
    {
        var holds = Holding(3, 0, 2);

        var plan = StandingPlans.StepDown(holds, departingCaregiverId: 1, toCaregiverId: null);

        // Caregiver 2 holds 0 and 3 holds 2: the first two go to 2 (0, then 1), the third ties at 2 and goes to 2 by Team order.
        Assert.Equal([2, 2, 2], plan.Moves.Select(m => m.ToCaregiverId).ToArray());
        Assert.Equal([0, 3, 2], After(plan));
    }

    [Fact]
    public void A_Team_of_two_sends_everything_to_the_other_Caregiver()
    {
        var plan = StandingPlans.StepDown(Holding(4, 1), departingCaregiverId: 2, toCaregiverId: null);

        Assert.Equal([1], plan.Moves.Select(m => m.ToCaregiverId).Distinct().ToArray());
        Assert.Equal([5, 0], After(plan));
    }

    [Fact]
    public void Sending_all_to_one_Caregiver_gives_them_the_whole_list()
    {
        var plan = StandingPlans.StepDown(Holding(3, 5, 1), departingCaregiverId: 1, toCaregiverId: 3);

        Assert.Equal([3, 3, 3], plan.Moves.Select(m => m.ToCaregiverId).ToArray());
        Assert.Equal([0, 5, 4], After(plan));
    }

    [Fact]
    public void A_departing_Caregivers_Households_move_in_name_order_and_the_plan_shows_every_Caregivers_before_and_after_without_a_waiting_row()
    {
        var holds = Holding(0, 0, 0);
        var theirs = Households("Zane", "Adams");
        var withTheirs = new StandingHolds(holds.CaregiverIds, new Dictionary<int, IReadOnlyList<PlanHousehold>> { [1] = theirs });

        var plan = StandingPlans.StepDown(withTheirs, departingCaregiverId: 1, toCaregiverId: 2);

        Assert.Equal([theirs[1].Id, theirs[0].Id], plan.Moves.Select(m => m.HouseholdId).ToArray());
        Assert.Equal([(1, 2, 0), (2, 0, 2), (3, 0, 0)], plan.Loads.Select(l => (l.CaregiverId!.Value, l.Before, l.After)).ToArray());
    }

    // ---- The even share ----

    [Theory]
    [InlineData(new[] { 10, 3, 0 }, 3, 4)]   // average 4.33, rounds to 4, the receiver holds none
    [InlineData(new[] { 5, 0, 0 }, 2, 2)]    // average 1.67 rounds to 2
    [InlineData(new[] { 6, 6, 0 }, 3, 4)]    // average 4
    [InlineData(new[] { 4, 4, 4 }, 1, 0)]    // already at the average
    [InlineData(new[] { 9, 1, 2 }, 1, 0)]    // above the average: never below zero
    [InlineData(new[] { 7, 2 }, 2, 3)]       // average 4.5 rounds up to 5, minus the 2 held
    [InlineData(new[] { 5, 1, 3 }, 3, 0)]    // average 3, holds 3
    public void The_even_share_is_the_receivers_shortfall_against_the_rounded_average_and_never_below_zero(int[] counts, int receiver, int expected)
    {
        Assert.Equal(expected, StandingPlans.EvenShare(Holding(counts), receiver));
    }

    [Fact]
    public void The_most_that_can_move_is_everything_the_others_hold()
    {
        Assert.Equal(9, StandingPlans.MostThatCanMove(Holding(4, 2, 5), receiverId: 2));
    }

    // ---- Taking from the largest loads ----

    [Fact]
    public void Taking_starts_from_the_largest_load_and_each_donor_gives_in_name_order()
    {
        var holds = Holding(5, 4, 0);

        var plan = StandingPlans.Take(holds, receiverId: 3, count: 3).Plan;

        // 5 gives (now 4), the tie between 4 and 4 goes to Team order so 1 gives again (now 3), then 2 gives.
        Assert.Equal([1, 1, 2], plan.Moves.Select(m => m.FromCaregiverId!.Value).ToArray());
        Assert.Equal([holds.Held[1][0].Id, holds.Held[1][1].Id, holds.Held[2][0].Id], plan.Moves.Select(m => m.HouseholdId).ToArray());
        Assert.All(plan.Moves, m => Assert.Equal(3, m.ToCaregiverId));
        Assert.Equal([3, 3, 3], After(plan));
    }

    [Fact]
    public void Taking_stops_at_the_number_asked_for()
    {
        var plan = StandingPlans.Take(Holding(5, 5, 0), receiverId: 3, count: 2).Plan;

        Assert.Equal(2, plan.Moves.Count);
    }

    [Fact]
    public void Taking_stops_early_when_the_donors_run_out_and_never_takes_from_the_receiver()
    {
        var plan = StandingPlans.Take(Holding(1, 1, 7), receiverId: 3, count: 50).Plan;

        Assert.Equal(2, plan.Moves.Count);
        Assert.DoesNotContain(plan.Moves, m => m.FromCaregiverId == 3);
        Assert.Equal([0, 0, 9], After(plan));
    }

    [Fact]
    public void Taking_with_no_number_takes_the_even_share_and_reports_it_with_the_most_that_can_move()
    {
        var take = StandingPlans.Take(Holding(8, 4, 0), receiverId: 3, count: null);

        Assert.Equal(4, take.EvenShare);
        Assert.Equal(12, take.MostThatCanMove);
        Assert.Equal(4, take.Plan.Moves.Count);
    }

    [Fact]
    public void A_Team_already_even_takes_nothing_unless_asked_but_can_still_be_asked()
    {
        var holds = Holding(4, 4, 4);

        var none = StandingPlans.Take(holds, receiverId: 1, count: null);
        var some = StandingPlans.Take(holds, receiverId: 1, count: 2);

        Assert.Equal(0, none.EvenShare);
        Assert.Empty(none.Plan.Moves);
        Assert.Equal(2, some.Plan.Moves.Count);
    }
}
