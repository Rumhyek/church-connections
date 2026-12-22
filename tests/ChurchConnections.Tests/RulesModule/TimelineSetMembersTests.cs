using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Tests.RulesModule;

/// <summary>Who is in each set the Timelines page can look at, from the rules module's own answers.</summary>
public class TimelineSetMembersTests
{
    private static readonly DateOnly Today = Scenario.Today;

    [Fact]
    public void A_Team_holds_the_Persons_its_Person_Rules_cover_and_the_members_of_Households_its_Household_Rules_cover()
    {
        var snapshot = new Scenario()
            .Team(1, TeamType.Committee).Team(2, TeamType.Standing)
            .Person(1).Person(2).Person(3, household: 20).Person(4, household: 20).Person(5, household: 21, status: Scenario.MovedAway)
            .Circumstance(1, Scenario.HomeBound)
            .Rule(1, Unit.Person, team: 1, circumstanceTypes: [Scenario.HomeBound])
            .Rule(2, Unit.Household, team: 2, statuses: [Scenario.Member])
            .Build();

        Assert.Equal([1], TimelineSetMembers.OfTeam(snapshot, 1, Today));
        // Household 20 is covered through either member, and then both are in the set; Persons 1 and 2 have a Household of their own.
        Assert.Equal([1, 2, 3, 4], TimelineSetMembers.OfTeam(snapshot, 2, Today));
    }

    [Fact]
    public void A_Person_covered_by_two_Rules_of_a_Team_is_in_its_set_once()
    {
        var snapshot = new Scenario().Person(1)
            .Rule(1, Unit.Person, team: 1).Rule(2, Unit.Person, team: 1, intervalDays: 7)
            .Build();

        Assert.Equal([1], TimelineSetMembers.OfTeam(snapshot, 1, Today));
    }

    [Fact]
    public void A_retired_Rule_covers_no_one_for_the_Team()
    {
        var snapshot = new Scenario().Person(1).Rule(1, team: 1, deleted: true).Build();

        Assert.Empty(TimelineSetMembers.OfTeam(snapshot, 1, Today));
    }

    [Fact]
    public void A_Caregivers_Standing_assignments_are_the_members_of_each_Household_held_and_any_single_Person_held_once()
    {
        var snapshot = new Scenario()
            .Person(1, household: 10).Person(2, household: 10).Person(3, household: 11).Person(4, household: 12).Person(5, household: 13)
            .Standing(caregiver: 9, household: 10).Standing(caregiver: 9, person: 4).Standing(caregiver: 9, household: 10, team: 2)
            .Standing(caregiver: 9, household: 13, deleted: true).Standing(caregiver: 8, household: 11)
            .Build();

        Assert.Equal([1, 2, 4], TimelineSetMembers.OfCaregiverStanding(snapshot, 9));
        Assert.Equal([3], TimelineSetMembers.OfCaregiverStanding(snapshot, 8));
        Assert.Equal([8, 9], TimelineSetMembers.CaregiversHoldingStanding(snapshot));
    }

    [Fact]
    public void A_Household_holds_its_members()
    {
        var snapshot = new Scenario().Person(1, household: 10).Person(2, household: 10).Person(3, household: 11).Person(4, household: 10, deleted: true).Build();

        Assert.Equal([1, 2], TimelineSetMembers.OfHousehold(snapshot, 10));
    }

    [Fact]
    public void A_Circumstance_type_holds_the_Persons_who_have_it_in_force_today_and_not_those_for_whom_it_has_ended_or_not_begun()
    {
        var snapshot = new Scenario().Person(1).Person(2).Person(3).Person(4)
            .Circumstance(1, Scenario.HomeBound)
            .Circumstance(2, Scenario.HomeBound, start: Scenario.DaysAgo(90), end: Scenario.DaysAgo(30))
            .Circumstance(3, Scenario.HomeBound, start: Today.AddDays(5))
            .Circumstance(4, Scenario.NewMember)
            .Build();

        Assert.Equal([1], TimelineSetMembers.OfCircumstanceType(snapshot, Scenario.HomeBound, Today));
    }

    [Fact]
    public void Everyone_is_each_Person_whose_Membership_status_counts_as_active()
    {
        var snapshot = new Scenario().Person(1).Person(2, status: Scenario.Attender).Person(3, status: Scenario.MovedAway).Person(4, deleted: true).Build();

        Assert.Equal([1, 2], TimelineSetMembers.Everyone(snapshot));
    }
}
