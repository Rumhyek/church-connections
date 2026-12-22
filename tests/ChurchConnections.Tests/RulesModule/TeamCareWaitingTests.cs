using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Tests.RulesModule;

/// <summary>The two ways a Team's rows are counted as waiting for a decision: no one going, and no Caregiver yet.</summary>
public class TeamCareWaitingTests
{
    private static readonly DateOnly Today = Scenario.Today;

    private static TeamCareList Build(Scenario scenario, int teamId = 1) =>
        TeamCare.Build(scenario.Build(), FineTuningValues.Defaults, Today, teamId);

    [Fact]
    public void No_one_going_is_the_due_rows_without_an_Assignment_and_matches_the_count_on_the_list()
    {
        var scenario = new Scenario().Person(1).Person(2).Person(3).Person(4, statusSetOn: Today).Person(5).Rule(1)
            .Connection(Scenario.DaysAgo(5), 7, [1])    // current
            .Connection(Scenario.DaysAgo(25), 7, [2])   // due soon
            .Connection(Scenario.DaysAgo(40), 7, [3])   // overdue
            .Connection(Scenario.DaysAgo(45), 7, [5])   // overdue, with an Assignment
            .Need(1, person: 4)
            .Assignment(caregiver: 7, rule: 1, person: 5);
        var list = Build(scenario);

        var waiting = TeamCare.NoOneGoing(list.Rows);

        Assert.Equal(["need:1", "rule:1:person:3", "rule:1:person:2"], waiting.Select(r => r.Key).ToArray());
        Assert.Equal(waiting.Count, list.NoOneGoingCount);
    }

    [Fact]
    public void Households_with_no_Caregiver_yet_ignore_state_Needs_and_the_Households_that_have_one_and_list_each_Household_once()
    {
        var scenario = new Scenario()
            .Team(1, TeamType.Standing, 7, 8)
            .Person(1, household: 10).Person(2, household: 10).Person(3, household: 11).Person(4, household: 12).Person(5, household: 13)
            .Rule(1, Unit.Household)
            .Rule(2, Unit.Person)
            .Connection(Scenario.DaysAgo(5), 7, [1])        // household 10 is current under rule 1
            .Standing(caregiver: 7, household: 11)          // household 11 has a Caregiver
            .Standing(caregiver: 8, person: 4)              // a single-Person exception for household 12
            .Need(1, person: 5);
        var list = Build(scenario);

        var waiting = TeamCare.HouseholdsWithNoCaregiver(scenario.Build(), list.Rows);

        var households = waiting.Select(r => r.Subject.Unit == Unit.Household ? r.Subject.Id : scenario.Build().Persons.Single(p => p.Id == r.Subject.Id).HouseholdId).Order().ToArray();
        Assert.Equal([10, 12, 13], households);
        Assert.DoesNotContain(waiting, r => r.Rank == CareRank.Need);
    }
}
