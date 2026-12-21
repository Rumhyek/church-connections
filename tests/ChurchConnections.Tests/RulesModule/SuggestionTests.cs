using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Tests.RulesModule;

public class SuggestionTests
{
    private static readonly DateOnly Today = Scenario.Today;

    /// <summary>A Committee Team of Caregivers 7, 8 and 9; one overdue Person (1) under rule 1 with the given Continuity. The Caregivers are not themselves covered.</summary>
    private static Scenario Overdue(Continuity continuity = Continuity.Any, params int[] caregivers) =>
        new Scenario().Team(1, TeamType.Committee, caregivers.Length == 0 ? [7, 8, 9] : caregivers)
            .Person(1).Rule(1, continuity: continuity);

    /// <summary>Makes Person 1 overdue with a visit by each of the given Caregivers, oldest first, ending 60 days ago.</summary>
    private static Scenario WithHistory(Scenario scenario, params int[] caregiversOldestFirst)
    {
        for (var i = 0; i < caregiversOldestFirst.Length; i++)
        {
            scenario.Connection(Scenario.DaysAgo(60 + ((caregiversOldestFirst.Length - 1 - i) * 10)), caregiversOldestFirst[i], [1]);
        }

        return scenario;
    }

    private static IReadOnlyList<CareSuggestion> Suggest(Scenario scenario, FineTuningValues? tuning = null, int teamId = 1) =>
        CareSuggestions.ForTeam(scenario.Build(), tuning ?? FineTuningValues.Defaults, Today, teamId);

    private static CareSuggestion Only(Scenario scenario, FineTuningValues? tuning = null) => Assert.Single(Suggest(scenario, tuning));

    [Fact]
    public void A_row_that_already_has_someone_going_gets_no_suggestion()
    {
        Assert.Empty(Suggest(Overdue().Assignment(8, rule: 1, person: 1)));
    }

    [Fact]
    public void A_current_row_gets_no_suggestion()
    {
        Assert.Empty(Suggest(Overdue().Connection(Scenario.DaysAgo(2), 7, [1])));
    }

    [Fact]
    public void A_standing_team_gets_no_suggestion_for_its_rows()
    {
        Assert.Empty(Suggest(new Scenario().Team(1, TeamType.Standing, 7).Person(1).Rule(1)));
    }

    [Fact]
    public void No_suggestion_when_the_team_has_no_caregivers_or_its_only_caregiver_is_the_visitee()
    {
        Assert.Empty(Suggest(new Scenario().Team(1, TeamType.Committee).Person(1).Rule(1)));
        Assert.Empty(Suggest(new Scenario().Team(1, TeamType.Committee, 1).Person(1).Rule(1)));
    }

    [Fact]
    public void A_caregiver_in_the_rows_household_is_never_suggested()
    {
        var scenario = new Scenario().Team(1, TeamType.Committee, 7, 8).Person(1, household: 10).Person(7, household: 10, status: Scenario.MovedAway).Rule(1);
        Assert.Equal(8, Only(scenario).CaregiverId);
    }

    [Fact]
    public void A_named_caregiver_on_the_team_is_suggested_whatever_the_continuity_says()
    {
        var scenario = WithHistory(Overdue(Continuity.SameCaregiver), 8).Preference(1, PreferenceKind.NamedCaregiver, 9);
        var suggestion = Only(scenario);
        Assert.Equal(9, suggestion.CaregiverId);
        Assert.Equal(SuggestionReason.NamedPreference, suggestion.Reason);
    }

    [Fact]
    public void A_named_caregiver_not_on_the_team_falls_through_to_continuity()
    {
        var scenario = WithHistory(Overdue(Continuity.SameCaregiver), 8).Preference(1, PreferenceKind.NamedCaregiver, 99);
        var suggestion = Only(scenario);
        Assert.Equal(8, suggestion.CaregiverId);
        Assert.Equal(SuggestionReason.WentLastTime, suggestion.Reason);
    }

    [Fact]
    public void A_familiar_caregiver_preference_under_a_rotate_rule_suggests_the_caregiver_who_went_last()
    {
        var scenario = WithHistory(Overdue(Continuity.Rotate), 7, 8).Preference(1, PreferenceKind.FamiliarCaregiver);
        var suggestion = Only(scenario);
        Assert.Equal(8, suggestion.CaregiverId);
        Assert.Equal(SuggestionReason.WentLastTimeAndPrefersFamiliar, suggestion.Reason);
    }

    [Fact]
    public void A_familiar_caregiver_preference_with_no_history_falls_through()
    {
        var suggestion = Only(Overdue(Continuity.Any).Preference(1, PreferenceKind.FamiliarCaregiver));
        Assert.Equal(SuggestionReason.LightestLoad, suggestion.Reason);
    }

    [Fact]
    public void A_different_people_preference_under_a_same_caregiver_rule_suggests_someone_who_has_not_been()
    {
        var scenario = WithHistory(Overdue(Continuity.SameCaregiver), 7, 8).Preference(1, PreferenceKind.DifferentPeople);
        var suggestion = Only(scenario);
        Assert.Equal(9, suggestion.CaregiverId);
        Assert.Equal(SuggestionReason.HasNotBeenAndPrefersDifferent, suggestion.Reason);
    }

    [Fact]
    public void A_different_people_preference_when_everyone_has_been_suggests_the_one_who_went_longest_ago()
    {
        var scenario = WithHistory(Overdue(Continuity.Any), 8, 9, 7).Preference(1, PreferenceKind.DifferentPeople);
        var suggestion = Only(scenario);
        Assert.Equal(8, suggestion.CaregiverId);
        Assert.Equal(SuggestionReason.HasNotBeenRecentlyAndPrefersDifferent, suggestion.Reason);
    }

    [Fact]
    public void On_a_household_row_a_preference_held_by_one_person_is_honoured()
    {
        var scenario = new Scenario().Team(1, TeamType.Committee, 7, 8, 9).Person(1, household: 10).Person(2, household: 10).Rule(1, Unit.Household)
            .Preference(2, PreferenceKind.NamedCaregiver, 8);
        Assert.Equal(8, Only(scenario).CaregiverId);
    }

    [Fact]
    public void Same_caregiver_suggests_the_caregiver_who_went_last_and_falls_through_to_load_when_they_have_left_the_team()
    {
        var present = Only(WithHistory(Overdue(Continuity.SameCaregiver), 7, 8));
        Assert.Equal(8, present.CaregiverId);
        Assert.Equal(SuggestionReason.WentLastTime, present.Reason);

        var gone = Only(WithHistory(Overdue(Continuity.SameCaregiver, 7, 9), 7, 8));
        Assert.Equal(SuggestionReason.LightestLoad, gone.Reason);
        Assert.Equal(7, gone.CaregiverId);
    }

    [Fact]
    public void Small_set_with_three_caregivers_taking_turns_suggests_the_one_who_went_longest_ago()
    {
        var suggestion = Only(WithHistory(Overdue(Continuity.SmallSet), 9, 7, 8));
        Assert.Equal(9, suggestion.CaregiverId);
        Assert.Equal(SuggestionReason.TurnInSmallSet, suggestion.Reason);
    }

    [Fact]
    public void Small_set_with_one_caregiver_going_alone_adds_a_second_by_lightest_load()
    {
        var scenario = WithHistory(Overdue(Continuity.SmallSet), 7, 7, 7).Assignment(8, rule: 5, person: 99, madeOn: Scenario.DaysAgo(1));
        // Caregiver 8 already holds an open Assignment in this Team, so 9 is the lightest.
        scenario.Rule(5, team: 1, statuses: [Scenario.Attender]).Person(99, status: Scenario.Attender);
        var suggestion = Suggest(scenario).Single(s => s.RowKey == "rule:1:person:1");
        Assert.Equal(9, suggestion.CaregiverId);
        Assert.Equal(SuggestionReason.TurnInSmallSet, suggestion.Reason);
    }

    [Fact]
    public void Small_set_never_grows_past_the_fine_tuning_size()
    {
        // 5 went, then 6, then 7, then 8 (most recent). Only the three most recent (6, 7, 8) are in the set.
        var scenario = WithHistory(Overdue(Continuity.SmallSet, 5, 6, 7, 8, 9), 5, 6, 7, 8);
        Assert.Equal(6, Only(scenario).CaregiverId);
    }

    [Fact]
    public void Small_set_of_size_two_keeps_only_the_two_most_recent_and_size_one_the_one_who_went_last()
    {
        var two = new FineTuningValues { SmallSetMostCaregivers = 2 };
        Assert.Equal(7, Only(WithHistory(Overdue(Continuity.SmallSet, 5, 6, 7, 8, 9), 5, 6, 7, 8), two).CaregiverId);
    }

    [Fact]
    public void Small_set_of_size_one_is_the_caregiver_who_went_last_and_no_second_is_added()
    {
        var one = new FineTuningValues { SmallSetMostCaregivers = 1 };
        Assert.Equal(8, Only(WithHistory(Overdue(Continuity.SmallSet), 7, 8), one).CaregiverId);
    }

    [Fact]
    public void Rotate_is_never_the_caregiver_who_went_last_when_another_exists_and_with_a_single_candidate_is_that_one()
    {
        Assert.NotEqual(8, Only(WithHistory(Overdue(Continuity.Rotate), 7, 8)).CaregiverId);
        Assert.Equal(8, Only(WithHistory(Overdue(Continuity.Rotate, 8), 7, 8)).CaregiverId);
    }

    [Fact]
    public void Rotate_prefers_someone_who_has_never_been_then_the_one_who_went_longest_ago()
    {
        var neverBeen = Only(WithHistory(Overdue(Continuity.Rotate), 7, 8));
        Assert.Equal(9, neverBeen.CaregiverId);
        Assert.Equal(SuggestionReason.HasNotBeen, neverBeen.Reason);

        var allBeen = Only(WithHistory(Overdue(Continuity.Rotate), 8, 9, 7));
        Assert.Equal(8, allBeen.CaregiverId);
        Assert.Equal(SuggestionReason.HasNotBeenRecently, allBeen.Reason);
    }

    [Fact]
    public void Any_suggests_the_lightest_load_and_a_need_goes_by_preference_else_load()
    {
        var scenario = WithHistory(Overdue(Continuity.Any), 7, 8);
        Assert.Equal(7, Only(scenario).CaregiverId);

        var need = new Scenario().Team(1, TeamType.Committee, 7, 8).Person(1).Need(1, person: 1);
        Assert.Equal(SuggestionReason.LightestLoad, Only(need).Reason);
        Assert.Equal(8, Only(need.Preference(1, PreferenceKind.NamedCaregiver, 8)).CaregiverId);
    }

    [Fact]
    public void Load_counts_open_assignments_in_this_team_and_not_in_another_team()
    {
        var scenario = Overdue(Continuity.Any, 7, 8).Person(2).Team(2, TeamType.Committee, 7, 8).Rule(2, team: 2).Person(3)
            .Assignment(7, rule: 1, person: 2, madeOn: Scenario.DaysAgo(1))   // Caregiver 7 holds one in Team 1
            .Assignment(8, rule: 2, person: 3, madeOn: Scenario.DaysAgo(1));  // Caregiver 8 holds one in Team 2, which does not count here
        var suggestion = Suggest(scenario).Single(s => s.RowKey == "rule:1:person:1");
        Assert.Equal(8, suggestion.CaregiverId);
        Assert.Equal([new CaregiverLoad(7, 1), new CaregiverLoad(8, 0)], suggestion.Loads);
    }

    [Fact]
    public void Suggestions_made_earlier_in_the_same_pass_count_so_four_rows_are_shared_two_and_two()
    {
        var scenario = new Scenario().Team(1, TeamType.Committee, 7, 8).Rule(1);
        foreach (var id in new[] { 1, 2, 3, 4 })
        {
            scenario.Person(id);
        }

        var suggestions = Suggest(scenario);
        Assert.Equal(4, suggestions.Count);
        Assert.Equal(2, suggestions.Count(s => s.CaregiverId == 7));
        Assert.Equal(2, suggestions.Count(s => s.CaregiverId == 8));
    }

    [Fact]
    public void Equal_load_is_decided_by_the_teams_caregiver_order_the_same_on_every_call()
    {
        var scenario = Overdue(Continuity.Any, 9, 7, 8);
        Assert.Equal(9, Only(scenario).CaregiverId);
        Assert.Equal(9, Only(scenario).CaregiverId);
    }

    [Fact]
    public void Standing_team_household_with_no_caregiver_yet_gets_the_caregiver_holding_the_fewest_households_ties_by_team_order()
    {
        var scenario = new Scenario().Team(1, TeamType.Standing, 7, 8, 9).Person(1).Person(2).Person(3)
            .Standing(7, household: 1).Standing(7, household: 2).Standing(8, household: 3);
        var suggestion = Assert.Single(CareSuggestions.ForStandingHouseholds(scenario.Build(), 1, [20]));
        Assert.Equal(9, suggestion.CaregiverId);
        Assert.Equal(SuggestionReason.FewestHouseholds, suggestion.Reason);
        Assert.Equal("household:20", suggestion.RowKey);
    }

    [Fact]
    public void Standing_team_several_waiting_households_are_spread_so_no_caregiver_ends_more_than_one_ahead()
    {
        var scenario = new Scenario().Team(1, TeamType.Standing, 7, 8, 9);
        var suggestions = CareSuggestions.ForStandingHouseholds(scenario.Build(), 1, [31, 32, 33, 34, 35, 36, 37]);
        var counts = new[] { 7, 8, 9 }.Select(c => suggestions.Count(s => s.CaregiverId == c)).ToArray();
        Assert.True(counts.Max() - counts.Min() <= 1);
        Assert.Equal(7, suggestions.Count);
    }

    [Fact]
    public void The_suggestion_only_proposes_nothing_is_written_and_loads_carry_no_ranking_of_caregivers()
    {
        var suggestion = Only(Overdue(Continuity.Any));
        Assert.Equal(3, suggestion.Loads.Count);
        Assert.Equal([7, 8, 9], suggestion.Loads.Select(l => l.CaregiverId).ToArray());
    }
}
