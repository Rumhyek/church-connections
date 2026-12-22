using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Tests.RulesModule;

public class ExtendedReviewDateTests
{
    private static readonly DateOnly Today = Scenario.Today;

    [Fact]
    public void A_review_date_still_ahead_is_extended_from_that_date()
    {
        Assert.Equal(Today.AddDays(5 + 14), CircumstanceReviews.ExtendedReviewDate(Today.AddDays(5), Today, 14));
    }

    [Fact]
    public void A_review_date_that_has_passed_is_extended_from_today_so_it_never_lands_in_the_past()
    {
        Assert.Equal(Today.AddDays(14), CircumstanceReviews.ExtendedReviewDate(Today.AddDays(-30), Today, 14));
    }

    [Fact]
    public void A_review_date_of_today_is_extended_from_today()
    {
        Assert.Equal(Today.AddDays(30), CircumstanceReviews.ExtendedReviewDate(Today, Today, 30));
    }
}
