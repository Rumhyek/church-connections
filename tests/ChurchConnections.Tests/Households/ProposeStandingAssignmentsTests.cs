using ChurchConnections.Abstractions.Households;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Tests.Households;

/// <summary>The proposals of the Households page. They save nothing; the plan functions themselves are tested in the rules module.</summary>
public class ProposeStandingAssignmentsTests : HouseholdsTest
{
    private async Task<(Scene Scene, int[] Households)> StartAsync(int households)
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        return (scene, await AddHouseholdsAsync(scene.Church, households));
    }

    [Fact]
    public async Task The_Suggestion_for_a_Household_is_the_Caregiver_holding_the_fewest_with_their_count()
    {
        var (scene, households) = await StartAsync(4);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[1]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, households[2]);

        var suggestion = await Propose(scene).SuggestAsync(scene.Team, households[3]);

        Assert.Equal(new StandingSuggestion(scene.Ben, "Ben Yarrowby", 0), suggestion);
    }

    [Fact]
    public async Task A_Household_already_held_does_not_count_against_its_Caregiver_in_the_Suggestion()
    {
        var (scene, households) = await StartAsync(3);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, households[1]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, households[2]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, (await AddHouseholdAsync(scene.Church, "Extra", "Jo")).Household);

        // Everyone holds 1 except Cara with 2; Ben holds this Household, so without it he holds 0.
        var suggestion = await Propose(scene).SuggestAsync(scene.Team, households[1]);

        Assert.Equal(scene.Ben, suggestion!.CaregiverId);
        Assert.Equal(0, suggestion.HouseholdCount);
    }

    [Fact]
    public async Task Suggesting_for_a_Household_the_Team_does_not_cover_is_refused()
    {
        var (scene, _) = await StartAsync(1);

        await Assert.ThrowsAsync<ArgumentException>(() => Propose(scene).SuggestAsync(scene.Team, 99999));
    }

    [Fact]
    public async Task Giving_out_proposes_each_waiting_Household_in_name_order_to_whoever_holds_the_fewest_and_saves_nothing()
    {
        var (scene, households) = await StartAsync(5);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);

        var proposal = await Propose(scene).ProposeGivingOutAsync(scene.Team);

        Assert.Equal(["Hh02", "Hh03", "Hh04", "Hh05"], proposal.Moves.Select(m => m.Name).ToArray());
        Assert.Equal([scene.Ben, scene.Cara, scene.Ada, scene.Ben], proposal.Moves.Select(m => m.ToCaregiverId).ToArray());
        Assert.All(proposal.Moves, m => Assert.Null(m.FromCaregiverId));
        Assert.Equal(
            [("Ada Wrenfield", 1, 2), ("Ben Yarrowby", 0, 2), ("Cara Zellmoor", 0, 1), ("No Caregiver yet", 4, 0)],
            proposal.Loads.Select(l => (l.Name, l.Before, l.After)).ToArray());
        Assert.Equal(4, (await ReadAsCoordinatorAsync(scene)).NoCaregiverCount);
    }

    [Fact]
    public async Task Giving_out_with_nobody_waiting_proposes_nothing()
    {
        var (scene, households) = await StartAsync(1);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);

        Assert.Empty((await Propose(scene).ProposeGivingOutAsync(scene.Team)).Moves);
    }

    [Fact]
    public async Task Stepping_down_spreads_the_Caregivers_Households_among_the_others_and_names_who_goes_where()
    {
        var (scene, households) = await StartAsync(4);
        foreach (var household in households)
        {
            await AddStandingAsync(scene.Church, scene.Team, scene.Ada, household);
        }

        var proposal = await Propose(scene).ProposeSteppingDownAsync(scene.Team, scene.Ada, null);

        Assert.Equal([scene.Ben, scene.Cara, scene.Ben, scene.Cara], proposal.Moves.Select(m => m.ToCaregiverId).ToArray());
        Assert.All(proposal.Moves, m => Assert.Equal(("Ada Wrenfield", scene.Ada), (m.FromCaregiverName, m.FromCaregiverId)));
        Assert.Equal([(scene.Ada, 4, 0), (scene.Ben, 0, 2), (scene.Cara, 0, 2)], proposal.Loads.Select(l => (l.CaregiverId!.Value, l.Before, l.After)).ToArray());
        Assert.Equal(["Ada Wrenfield", "Ben Yarrowby", "Cara Zellmoor"], proposal.Loads.Select(l => l.Name).ToArray());
        Assert.DoesNotContain(proposal.Loads, l => l.CaregiverId is null);
    }

    [Fact]
    public async Task Stepping_down_can_send_everything_to_one_Caregiver()
    {
        var (scene, households) = await StartAsync(3);
        foreach (var household in households)
        {
            await AddStandingAsync(scene.Church, scene.Team, scene.Ada, household);
        }

        var proposal = await Propose(scene).ProposeSteppingDownAsync(scene.Team, scene.Ada, scene.Cara);

        Assert.All(proposal.Moves, m => Assert.Equal(scene.Cara, m.ToCaregiverId));
        Assert.Equal([(scene.Ada, 3, 0), (scene.Ben, 0, 0), (scene.Cara, 0, 3)], proposal.Loads.Select(l => (l.CaregiverId!.Value, l.Before, l.After)).ToArray());
    }

    [Fact]
    public async Task Stepping_down_names_a_Caregiver_who_is_on_the_Team_and_not_the_same_one_twice()
    {
        var (scene, _) = await StartAsync(1);
        var stranger = await scene.Church.AddPersonAsync("Sol", "Nowhere", status: "Inactive");

        await Assert.ThrowsAsync<ArgumentException>(() => Propose(scene).ProposeSteppingDownAsync(scene.Team, stranger, null));
        await Assert.ThrowsAsync<ArgumentException>(() => Propose(scene).ProposeSteppingDownAsync(scene.Team, scene.Ada, scene.Ada));
        await Assert.ThrowsAsync<ArgumentException>(() => Propose(scene).ProposeSteppingDownAsync(scene.Team, scene.Ada, stranger));
    }

    [Fact]
    public async Task Taking_proposes_the_even_share_from_the_largest_loads_for_a_Caregiver_who_holds_none()
    {
        var (scene, households) = await StartAsync(6);
        foreach (var household in households.Take(4))
        {
            await AddStandingAsync(scene.Church, scene.Team, scene.Ada, household);
        }

        foreach (var household in households.Skip(4))
        {
            await AddStandingAsync(scene.Church, scene.Team, scene.Cara, household);
        }

        var take = await Propose(scene).ProposeTakingAsync(scene.Team, scene.Ben, null);

        Assert.Equal(2, take.EvenShare);
        Assert.Equal(6, take.MostThatCanMove);
        Assert.Equal(["Hh01", "Hh02"], take.Proposal.Moves.Select(m => m.Name).ToArray());
        Assert.All(take.Proposal.Moves, m => Assert.Equal((scene.Ada, scene.Ben), (m.FromCaregiverId!.Value, m.ToCaregiverId)));
        Assert.Equal([(scene.Ada, 4, 2), (scene.Ben, 0, 2), (scene.Cara, 2, 2)], take.Proposal.Loads.Select(l => (l.CaregiverId!.Value, l.Before, l.After)).ToArray());
    }

    [Fact]
    public async Task Taking_a_number_asked_for_is_cut_to_what_the_others_hold_and_saves_nothing()
    {
        var (scene, households) = await StartAsync(2);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, households[1]);

        var take = await Propose(scene).ProposeTakingAsync(scene.Team, scene.Ben, 10);

        Assert.Equal(2, take.Proposal.Moves.Count);
        Assert.Equal(2, take.MostThatCanMove);
        Assert.Equal(scene.Ada, await HolderAsync(scene.Church, scene.Team, households[0]));
    }

    [Fact]
    public async Task Taking_names_a_receiver_who_is_on_the_Team()
    {
        var (scene, _) = await StartAsync(1);
        var stranger = await scene.Church.AddPersonAsync("Sol", "Nowhere", status: "Inactive");

        await Assert.ThrowsAsync<ArgumentException>(() => Propose(scene).ProposeTakingAsync(scene.Team, stranger, null));
    }
}
