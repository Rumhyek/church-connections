using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Tests.RulesModule;

/// <summary>Which Households a Standing Team's Rules cover, who holds each, and when each was last visited.</summary>
public class StandingHouseholdsTests
{
    private static readonly DateOnly Today = Scenario.Today;

    private static Scenario StandingTeam() => new Scenario().Team(1, TeamType.Standing, 7, 8, 9);

    private static IReadOnlyList<StandingHouseholdRow> Read(Scenario scenario) =>
        StandingHouseholds.Read(scenario.Build(), FineTuningValues.Defaults, Today, 1);

    [Fact]
    public void A_covered_Household_with_no_Standing_assignment_reads_as_having_no_Caregiver()
    {
        var rows = Read(StandingTeam().Person(1, household: 10).Rule(1, Unit.Household));

        var row = Assert.Single(rows);
        Assert.Equal(10, row.HouseholdId);
        Assert.Null(row.CaregiverId);
    }

    [Fact]
    public void A_Household_no_Rule_covers_is_not_listed()
    {
        var rows = Read(StandingTeam().Person(1, household: 10, status: Scenario.MovedAway).Person(2, household: 11).Rule(1, Unit.Household).Standing(7, household: 10));

        Assert.Equal([11], rows.Select(r => r.HouseholdId).ToArray());
    }

    [Fact]
    public void A_Household_is_listed_once_when_two_Rules_cover_it_and_has_one_Caregiver_under_both()
    {
        var rows = Read(StandingTeam().Person(1, household: 10).Rule(1, Unit.Household).Rule(2, Unit.Household, intervalDays: 90).Standing(8, household: 10));

        var row = Assert.Single(rows);
        Assert.Equal(8, row.CaregiverId);
    }

    [Fact]
    public void A_Person_Rule_lists_the_Persons_Household_once_however_many_of_its_members_it_covers()
    {
        var rows = Read(StandingTeam().Person(1, household: 10).Person(2, household: 10).Person(3, household: 11).Rule(1, Unit.Person).Standing(9, household: 10));

        Assert.Equal([(10, (int?)9), (11, null)], rows.Select(r => (r.HouseholdId, r.CaregiverId)).ToArray());
    }

    [Fact]
    public void A_replaced_Standing_assignment_is_ignored_and_a_single_Person_exception_is_not_the_Households_Caregiver()
    {
        var rows = Read(StandingTeam().Person(1, household: 10).Person(2, household: 10).Rule(1, Unit.Household)
            .Standing(7, household: 10, deleted: true).Standing(8, household: 10).Standing(9, person: 2));

        Assert.Equal(8, Assert.Single(rows).CaregiverId);
    }

    [Fact]
    public void A_Standing_assignment_of_another_Team_is_not_this_Teams()
    {
        var rows = Read(StandingTeam().Team(2, TeamType.Standing, 7).Person(1, household: 10).Rule(1, Unit.Household).Standing(7, household: 10, team: 2));

        Assert.Null(Assert.Single(rows).CaregiverId);
    }

    [Fact]
    public void The_last_Connection_is_the_latest_that_counted_under_any_of_the_Teams_Rules()
    {
        var scenario = StandingTeam().Person(1, household: 10).Rule(1, Unit.Household).Rule(2, Unit.Household, kinds: [Scenario.Card])
            .Connection(Scenario.DaysAgo(200), 7, [1])
            .Connection(Scenario.DaysAgo(40), 7, [1], kind: Scenario.Card)
            .Connection(Scenario.DaysAgo(5), 7, [1], outcome: Outcome.Attempted);

        Assert.Equal(Scenario.DaysAgo(40), Assert.Single(Read(scenario)).LastConnectionDate);
    }

    [Fact]
    public void A_Household_never_visited_has_no_last_Connection()
    {
        Assert.Null(Assert.Single(Read(StandingTeam().Person(1, household: 10).Rule(1, Unit.Household))).LastConnectionDate);
    }

    [Fact]
    public void A_Committee_Team_has_no_Households_to_assign()
    {
        var scenario = new Scenario().Person(1, household: 10).Rule(1, Unit.Household).Standing(7, household: 10);

        Assert.Empty(Read(scenario));
    }

    [Fact]
    public void The_rows_are_in_Household_identifier_order()
    {
        var rows = Read(StandingTeam().Person(1, household: 12).Person(2, household: 10).Person(3, household: 11).Rule(1, Unit.Household));

        Assert.Equal([10, 11, 12], rows.Select(r => r.HouseholdId).ToArray());
    }
}
