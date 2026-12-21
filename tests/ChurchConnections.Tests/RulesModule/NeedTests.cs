using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Tests.RulesModule;

public class NeedTests
{
    private static readonly DateOnly Today = Scenario.Today;

    private static bool IsOpen(Scenario scenario, int needId = 1) =>
        CareNeeds.OpenNeeds(scenario.Build(), Today).Any(n => n.Id == needId);

    private static Scenario WithNeed() => new Scenario().Person(1).Person(2).Need(1, person: 1, raisedOn: Scenario.DaysAgo(10));

    [Fact]
    public void A_need_with_nothing_logged_from_it_and_no_manual_close_is_open()
    {
        Assert.True(IsOpen(WithNeed()));
    }

    [Fact]
    public void A_completed_connection_logged_from_the_need_closes_it()
    {
        Assert.False(IsOpen(WithNeed().Connection(Scenario.DaysAgo(2), 7, [1], need: 1)));
    }

    [Fact]
    public void A_completed_connection_with_the_same_person_and_reason_not_logged_from_the_need_does_not_close_it()
    {
        Assert.True(IsOpen(WithNeed().Connection(Scenario.DaysAgo(2), 7, [1], reason: Scenario.WeCare)));
    }

    [Theory]
    [InlineData(Outcome.Attempted)]
    [InlineData(Outcome.Declined)]
    public void An_attempted_or_declined_connection_logged_from_the_need_leaves_it_open(Outcome outcome)
    {
        Assert.True(IsOpen(WithNeed().Connection(Scenario.DaysAgo(2), 7, [1], need: 1, outcome: outcome)));
    }

    [Fact]
    public void A_deleted_connection_logged_from_the_need_leaves_it_open_so_deleting_the_one_that_closed_it_reopens_it()
    {
        Assert.False(IsOpen(WithNeed().Connection(Scenario.DaysAgo(2), 7, [1], need: 1)));
        Assert.True(IsOpen(WithNeed().Connection(Scenario.DaysAgo(2), 7, [1], need: 1, deleted: true)));
    }

    [Fact]
    public void A_second_completed_connection_logged_from_a_reopened_need_closes_it_again()
    {
        var scenario = WithNeed().Connection(Scenario.DaysAgo(3), 7, [1], need: 1, outcome: Outcome.Attempted).Connection(Scenario.DaysAgo(1), 7, [1], need: 1);
        Assert.False(IsOpen(scenario));
    }

    [Fact]
    public void A_need_closed_by_hand_is_closed_whatever_happens_to_a_connection_logged_from_it()
    {
        var scenario = new Scenario().Person(1).Need(1, person: 1, closedOn: Scenario.DaysAgo(1))
            .Connection(Scenario.DaysAgo(2), 7, [1], need: 1, outcome: Outcome.Attempted);
        Assert.False(IsOpen(scenario));
    }

    [Fact]
    public void Two_needs_for_the_same_person_are_closed_one_at_a_time()
    {
        var scenario = new Scenario().Person(1).Need(1, person: 1).Need(2, person: 1).Connection(Scenario.DaysAgo(1), 7, [1], need: 1);
        Assert.False(IsOpen(scenario, 1));
        Assert.True(IsOpen(scenario, 2));
    }

    [Fact]
    public void A_need_not_yet_raised_on_the_day_asked_about_is_not_open()
    {
        Assert.False(IsOpen(new Scenario().Person(1).Need(1, person: 1, raisedOn: Today.AddDays(1))));
    }
}
