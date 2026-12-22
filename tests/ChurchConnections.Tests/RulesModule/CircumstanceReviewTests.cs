using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Tests.RulesModule;

public class CircumstanceReviewTests
{
    private static readonly DateOnly Today = Scenario.Today;

    private static IReadOnlyList<CircumstanceReview> Review(Scenario scenario, FineTuningValues? tuning = null) =>
        CircumstanceReviews.UpForReview(scenario.Build(), tuning ?? FineTuningValues.Defaults, Today);

    private static Scenario One(DateOnly? review, DateOnly? start = null, DateOnly? end = null) =>
        new Scenario().Person(1).Circumstance(1, Scenario.HomeBound, start: start, review: review, end: end);

    [Fact]
    public void A_review_date_7_days_away_is_up_for_review_with_the_default_lead_and_8_days_away_is_not()
    {
        Assert.Single(Review(One(Today.AddDays(7))));
        Assert.Empty(Review(One(Today.AddDays(8))));
    }

    [Fact]
    public void On_its_review_date_and_after_it_the_circumstance_is_still_up_for_review_and_still_in_force()
    {
        Assert.Equal(0, Review(One(Today)).Single().DaysUntilReview);
        var late = Review(One(Today.AddDays(-20))).Single();
        Assert.Equal(-20, late.DaysUntilReview);

        var scenario = One(Today.AddDays(-20)).Rule(1, circumstanceTypes: [Scenario.HomeBound]);
        Assert.Single(RuleCoverage.GetCovered(scenario.Build(), Today));
    }

    [Fact]
    public void The_lead_time_in_fine_tuning_is_used()
    {
        Assert.Empty(Review(One(Today.AddDays(1)), new FineTuningValues { CircumstanceReviewLeadDays = 0 }));
        Assert.Single(Review(One(Today), new FineTuningValues { CircumstanceReviewLeadDays = 0 }));
        Assert.Single(Review(One(Today.AddDays(14)), new FineTuningValues { CircumstanceReviewLeadDays = 14 }));
        Assert.Empty(Review(One(Today.AddDays(15)), new FineTuningValues { CircumstanceReviewLeadDays = 14 }));
    }

    [Fact]
    public void An_ongoing_ended_or_not_yet_started_circumstance_is_never_up_for_review()
    {
        Assert.Empty(Review(One(null)));
        Assert.Empty(Review(One(Today.AddDays(-5), end: Today.AddDays(-1))));
        Assert.Empty(Review(One(Today.AddDays(2), start: Today.AddDays(1))));
    }

    [Fact]
    public void Moving_the_review_date_out_beyond_the_lead_takes_it_off_the_list()
    {
        Assert.Single(Review(One(Today.AddDays(3))));
        Assert.Empty(Review(One(Today.AddDays(40))));
    }

    [Fact]
    public void Several_are_returned_soonest_review_date_first_in_the_same_order_every_time()
    {
        var scenario = new Scenario().Person(1).Person(2).Person(3)
            .Circumstance(1, Scenario.HomeBound, review: Today.AddDays(5))
            .Circumstance(2, Scenario.HomeBound, review: Today.AddDays(-3))
            .Circumstance(3, Scenario.HomeBound, review: Today.AddDays(5));
        var ids = Review(scenario).Select(r => r.PersonId).ToArray();
        Assert.Equal([2, 1, 3], ids);
        Assert.Equal(ids, Review(scenario).Select(r => r.PersonId).ToArray());
    }

    [Fact]
    public void A_deleted_persons_circumstance_is_not_listed()
    {
        Assert.Empty(Review(new Scenario().Person(1, deleted: true).Circumstance(1, Scenario.HomeBound, review: Today)));
    }
}
