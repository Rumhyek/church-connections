using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;

namespace ChurchConnections.Tests.RulesModule;

public class CoverageTests
{
    private static readonly DateOnly Today = Scenario.Today;

    private static int[] Covered(Scenario scenario, int ruleId = 1, DateOnly? day = null)
    {
        var snapshot = scenario.Build();
        var rule = snapshot.Rules.Single(r => r.Id == ruleId);
        return RuleCoverage.GetCovered(snapshot, rule, day ?? Today).Select(c => c.Subject.Id).Order().ToArray();
    }

    [Fact]
    public void A_person_with_a_covered_status_matches_a_rule_that_lists_no_circumstance_types()
    {
        var scenario = new Scenario().Person(1).Rule(1);
        Assert.Equal([1], Covered(scenario));
    }

    [Fact]
    public void A_person_with_a_status_the_rule_does_not_list_is_not_covered_even_with_a_matching_circumstance()
    {
        var scenario = new Scenario().Person(1, status: Scenario.Attender)
            .Circumstance(1, Scenario.HomeBound)
            .Rule(1, circumstanceTypes: [Scenario.HomeBound]);
        Assert.Empty(Covered(scenario));
    }

    [Fact]
    public void A_rule_listing_circumstance_types_covers_a_person_who_has_one_in_force_and_not_one_who_has_none()
    {
        var scenario = new Scenario().Person(1).Person(2)
            .Circumstance(1, Scenario.HomeBound)
            .Rule(1, circumstanceTypes: [Scenario.HomeBound]);
        Assert.Equal([1], Covered(scenario));
    }

    [Fact]
    public void A_rule_listing_two_circumstance_types_covers_a_person_with_either()
    {
        var scenario = new Scenario().Person(1).Person(2).Person(3)
            .Circumstance(1, Scenario.HomeBound)
            .Circumstance(2, Scenario.NewMember)
            .Rule(1, circumstanceTypes: [Scenario.HomeBound, Scenario.NewMember]);
        Assert.Equal([1, 2], Covered(scenario));
    }

    [Fact]
    public void A_circumstance_that_starts_tomorrow_does_not_yet_cover_but_one_that_ends_today_still_does_and_one_that_ended_yesterday_does_not()
    {
        var scenario = new Scenario().Person(1).Person(2).Person(3)
            .Circumstance(1, Scenario.HomeBound, start: Today.AddDays(1))
            .Circumstance(2, Scenario.HomeBound, end: Today)
            .Circumstance(3, Scenario.HomeBound, end: Today.AddDays(-1))
            .Rule(1, circumstanceTypes: [Scenario.HomeBound]);
        Assert.Equal([2], Covered(scenario));
    }

    [Fact]
    public void A_temporary_circumstance_past_its_review_date_and_not_ended_still_covers()
    {
        var scenario = new Scenario().Person(1)
            .Circumstance(1, Scenario.HomeBound, review: Today.AddDays(-40))
            .Rule(1, circumstanceTypes: [Scenario.HomeBound]);
        Assert.Equal([1], Covered(scenario));
    }

    [Fact]
    public void A_household_rule_covers_a_household_with_one_matching_person_among_several_who_do_not()
    {
        var scenario = new Scenario().Person(1, household: 10).Person(2, household: 10, status: Scenario.MovedAway).Person(3, household: 10, status: Scenario.MovedAway)
            .Rule(1, Unit.Household);
        Assert.Equal([10], Covered(scenario));
    }

    [Fact]
    public void A_household_rule_does_not_cover_a_household_none_of_whose_persons_match()
    {
        var scenario = new Scenario().Person(1, household: 10, status: Scenario.MovedAway).Rule(1, Unit.Household);
        Assert.Empty(Covered(scenario));
    }

    [Fact]
    public void A_household_of_one_person_is_covered_by_a_household_rule()
    {
        var scenario = new Scenario().Person(1).Rule(1, Unit.Household);
        Assert.Equal([1], Covered(scenario));
    }

    [Fact]
    public void A_deleted_rule_covers_no_one()
    {
        var scenario = new Scenario().Person(1).Rule(1, deleted: true);
        Assert.Empty(Covered(scenario));
    }

    [Fact]
    public void A_deleted_person_is_not_covered_and_does_not_make_their_household_covered()
    {
        var scenario = new Scenario().Person(1, household: 10, deleted: true).Person(2, household: 11)
            .Rule(1).Rule(2, Unit.Household);
        Assert.Equal([2], Covered(scenario, 1));
        Assert.Equal([11], Covered(scenario, 2));
    }

    [Fact]
    public void A_person_covered_by_two_rules_appears_under_both()
    {
        var scenario = new Scenario().Person(1).Rule(1).Rule(2, intervalDays: 365);
        Assert.Equal([1], Covered(scenario, 1));
        Assert.Equal([1], Covered(scenario, 2));
    }

    [Fact]
    public void Covered_since_is_the_latest_of_the_rule_date_the_circumstance_start_and_the_status_date()
    {
        var byRule = new Scenario().Person(1, statusSetOn: new(2022, 1, 1)).Circumstance(1, Scenario.HomeBound, start: new(2023, 1, 1))
            .Rule(1, tookEffectOn: new(2024, 1, 1), circumstanceTypes: [Scenario.HomeBound]);
        var byCircumstance = new Scenario().Person(1, statusSetOn: new(2022, 1, 1)).Circumstance(1, Scenario.HomeBound, start: new(2025, 1, 1))
            .Rule(1, tookEffectOn: new(2024, 1, 1), circumstanceTypes: [Scenario.HomeBound]);
        var byStatus = new Scenario().Person(1, statusSetOn: new(2026, 1, 1)).Circumstance(1, Scenario.HomeBound, start: new(2025, 1, 1))
            .Rule(1, tookEffectOn: new(2024, 1, 1), circumstanceTypes: [Scenario.HomeBound]);

        Assert.Equal(new DateOnly(2024, 1, 1), SinceOf(byRule));
        Assert.Equal(new DateOnly(2025, 1, 1), SinceOf(byCircumstance));
        Assert.Equal(new DateOnly(2026, 1, 1), SinceOf(byStatus));
    }

    [Fact]
    public void A_rule_that_lists_no_circumstance_types_ignores_circumstance_dates()
    {
        var scenario = new Scenario().Person(1, statusSetOn: new(2022, 1, 1)).Circumstance(1, Scenario.HomeBound, start: new(2026, 6, 1))
            .Rule(1, tookEffectOn: new(2021, 1, 1));
        Assert.Equal(new DateOnly(2022, 1, 1), SinceOf(scenario));
    }

    [Fact]
    public void A_person_with_two_matching_circumstances_uses_the_earlier_start()
    {
        var scenario = new Scenario().Person(1)
            .Circumstance(1, Scenario.HomeBound, start: new(2026, 3, 1))
            .Circumstance(1, Scenario.NewMember, start: new(2026, 1, 1))
            .Rule(1, circumstanceTypes: [Scenario.HomeBound, Scenario.NewMember]);
        Assert.Equal(new DateOnly(2026, 1, 1), SinceOf(scenario));
    }

    [Fact]
    public void A_household_uses_the_earliest_covered_since_across_its_matching_persons_and_never_earlier_than_the_rule()
    {
        var scenario = new Scenario()
            .Person(1, household: 10, statusSetOn: new(2026, 5, 1))
            .Person(2, household: 10, statusSetOn: new(2026, 2, 1))
            .Person(3, household: 10, statusSetOn: new(2020, 1, 1), status: Scenario.MovedAway)
            .Rule(1, Unit.Household, tookEffectOn: new(2026, 1, 1));
        Assert.Equal(new DateOnly(2026, 2, 1), SinceOf(scenario));

        var early = new Scenario().Person(1, household: 10, statusSetOn: new(2021, 1, 1)).Rule(1, Unit.Household, tookEffectOn: new(2026, 1, 1));
        Assert.Equal(new DateOnly(2026, 1, 1), SinceOf(early));
    }

    private static DateOnly SinceOf(Scenario scenario)
    {
        var snapshot = scenario.Build();
        return RuleCoverage.GetCovered(snapshot, snapshot.Rules.Single(), Today).Single().CoveredSince;
    }

    [Fact]
    public void An_active_person_no_rule_covers_is_uncovered()
    {
        var scenario = new Scenario().Person(1).Person(2, status: Scenario.Attender).Rule(1);
        Assert.Equal([2], RuleCoverage.Uncovered(scenario.Build(), Today));
    }

    [Fact]
    public void A_person_covered_only_through_their_households_rule_is_not_uncovered()
    {
        var scenario = new Scenario().Person(1, household: 10).Person(2, household: 10, status: Scenario.Attender).Rule(1, Unit.Household);
        Assert.Empty(RuleCoverage.Uncovered(scenario.Build(), Today));
    }

    [Fact]
    public void A_person_whose_status_does_not_count_as_active_is_never_uncovered_and_nor_is_a_deleted_person()
    {
        var scenario = new Scenario().Person(1, status: Scenario.MovedAway).Person(2, deleted: true);
        Assert.Empty(RuleCoverage.Uncovered(scenario.Build(), Today));
    }

    [Fact]
    public void Retiring_the_only_rule_or_ending_the_only_circumstance_makes_a_person_uncovered()
    {
        var retired = new Scenario().Person(1).Rule(1, deleted: true);
        var ended = new Scenario().Person(1).Circumstance(1, Scenario.HomeBound, end: Today.AddDays(-1))
            .Rule(1, circumstanceTypes: [Scenario.HomeBound]);
        Assert.Equal([1], RuleCoverage.Uncovered(retired.Build(), Today));
        Assert.Equal([1], RuleCoverage.Uncovered(ended.Build(), Today));
    }

    [Fact]
    public void The_preview_with_a_replacement_set_of_rules_names_exactly_who_the_change_leaves_without_a_rule()
    {
        var scenario = new Scenario().Person(1).Person(2, status: Scenario.Attender).Person(3, status: Scenario.Attender)
            .Rule(1).Rule(2, statuses: [Scenario.Attender]);
        var snapshot = scenario.Build();
        var replacement = snapshot.Rules
            .Select(r => r.Id == 2 ? r with { CoveredMembershipStatusIds = new HashSet<int> { Scenario.Member } } : r)
            .ToList();

        var preview = RuleCoverage.PreviewChange(snapshot, Today, replacement);

        Assert.Equal([2, 3], preview.NewlyUncoveredPersonIds);
        Assert.Empty(preview.NewlyCoveredPersonIds);
    }
}
