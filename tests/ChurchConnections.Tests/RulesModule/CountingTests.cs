using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Tests.RulesModule;

public class CountingTests
{
    private static readonly DateOnly Today = Scenario.Today;

    private static int[] Counting(Scenario scenario, CareSubject subject, int ruleId = 1, DateOnly? day = null)
    {
        var snapshot = scenario.Build();
        return RuleStates.CountingConnections(snapshot, snapshot.Rules.Single(r => r.Id == ruleId), subject, day ?? Today).Select(c => c.Id).ToArray();
    }

    private static Scenario Base() => new Scenario().Person(1).Person(2, household: 1).Person(3, household: 1).Person(4, household: 9).Rule(1);

    [Fact]
    public void A_completed_connection_with_an_accepted_kind_counts()
    {
        Assert.Equal([1], Counting(Base().Connection(Scenario.DaysAgo(5), 7, [1]), CareSubject.OfPerson(1)));
    }

    [Theory]
    [InlineData(Outcome.Attempted)]
    [InlineData(Outcome.Declined)]
    public void An_attempted_or_declined_connection_does_not_count(Outcome outcome)
    {
        Assert.Empty(Counting(Base().Connection(Scenario.DaysAgo(5), 7, [1], outcome: outcome), CareSubject.OfPerson(1)));
    }

    [Fact]
    public void A_deleted_connection_does_not_count()
    {
        Assert.Empty(Counting(Base().Connection(Scenario.DaysAgo(5), 7, [1], deleted: true), CareSubject.OfPerson(1)));
    }

    [Fact]
    public void A_connection_with_a_kind_the_rule_does_not_accept_does_not_count_and_a_rule_accepting_two_kinds_counts_either()
    {
        var card = Base().Connection(Scenario.DaysAgo(5), 7, [1], kind: Scenario.Card);
        Assert.Empty(Counting(card, CareSubject.OfPerson(1)));

        var both = new Scenario().Person(1).Rule(1, kinds: [Scenario.Visit, Scenario.Card])
            .Connection(Scenario.DaysAgo(5), 7, [1], kind: Scenario.Card).Connection(Scenario.DaysAgo(4), 7, [1]);
        Assert.Equal([1, 2], Counting(both, CareSubject.OfPerson(1)));
    }

    [Fact]
    public void A_rule_listing_no_reasons_counts_any_reason_and_one_listing_reasons_counts_only_those()
    {
        var any = Base().Connection(Scenario.DaysAgo(5), 7, [1], reason: Scenario.Illness);
        Assert.Equal([1], Counting(any, CareSubject.OfPerson(1)));

        var listed = new Scenario().Person(1).Rule(1, reasons: [Scenario.WeCare])
            .Connection(Scenario.DaysAgo(5), 7, [1], reason: Scenario.Illness).Connection(Scenario.DaysAgo(4), 7, [1], reason: Scenario.WeCare);
        Assert.Equal([2], Counting(listed, CareSubject.OfPerson(1)));
    }

    [Fact]
    public void One_connection_counts_toward_every_rule_that_accepts_it_and_only_those()
    {
        var scenario = new Scenario().Person(1).Rule(1).Rule(2, kinds: [Scenario.Visit, Scenario.Card]).Rule(3, kinds: [Scenario.Card])
            .Connection(Scenario.DaysAgo(5), 7, [1]);
        Assert.Equal([1], Counting(scenario, CareSubject.OfPerson(1), 1));
        Assert.Equal([1], Counting(scenario, CareSubject.OfPerson(1), 2));
        Assert.Empty(Counting(scenario, CareSubject.OfPerson(1), 3));
    }

    [Fact]
    public void A_person_rule_counts_a_connection_for_each_visitee_and_not_for_a_household_member_who_was_not_one()
    {
        var scenario = Base().Connection(Scenario.DaysAgo(5), 7, [1, 2, 4]);
        Assert.Equal([1], Counting(scenario, CareSubject.OfPerson(1)));
        Assert.Equal([1], Counting(scenario, CareSubject.OfPerson(2)));
        Assert.Equal([1], Counting(scenario, CareSubject.OfPerson(4)));
        Assert.Empty(Counting(scenario, CareSubject.OfPerson(3)));
    }

    [Fact]
    public void A_household_rule_counts_a_connection_with_any_one_member_and_once_however_many()
    {
        var scenario = new Scenario().Person(1).Person(2, household: 1).Person(4, household: 9).Rule(1, Unit.Household)
            .Connection(Scenario.DaysAgo(5), 7, [2]).Connection(Scenario.DaysAgo(4), 7, [1, 2]).Connection(Scenario.DaysAgo(3), 7, [4]);
        Assert.Equal([1, 2], Counting(scenario, CareSubject.OfHousehold(1)));
    }

    [Fact]
    public void Who_made_the_connection_and_for_which_team_play_no_part()
    {
        var scenario = Base().Team(2, TeamType.Standing, 8).Connection(Scenario.DaysAgo(5), 99, [1], team: 2);
        Assert.Equal([1], Counting(scenario, CareSubject.OfPerson(1)));
    }

    [Fact]
    public void A_connection_dated_after_the_day_asked_about_does_not_count()
    {
        var scenario = Base().Connection(Today.AddDays(1), 7, [1]);
        Assert.Empty(Counting(scenario, CareSubject.OfPerson(1)));
        Assert.Equal([1], Counting(scenario, CareSubject.OfPerson(1), day: Today.AddDays(1)));
    }
}
