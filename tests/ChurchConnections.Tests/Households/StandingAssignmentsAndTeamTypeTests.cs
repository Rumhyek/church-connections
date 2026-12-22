using ChurchConnections.Abstractions.Households;
using ChurchConnections.Abstractions.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Households;

/// <summary>Standing assignments survive a change of Team type: kept but not used as a Committee, back in force as Standing.</summary>
public class StandingAssignmentsAndTeamTypeTests : HouseholdsTest
{
    private async Task<(Scene Scene, int[] Households)> StartAsync(int households)
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        return (scene, await AddHouseholdsAsync(scene.Church, households));
    }

    private async Task SetTypeAsync(Scene scene, int teamId, TeamType type)
    {
        var teams = Households(scene.Church, scene.Church.AdminLoginId).GetRequiredService<IGetTeamsService>();
        var team = (await teams.GetAsync()).Single(t => t.Id == teamId);
        var draft = new TeamDraft(team.Id, team.Name, type, team.Coordinator?.PersonId, team.Caregivers.Select(c => c.PersonId).ToList());
        var result = await Households(scene.Church, scene.Church.AdminLoginId).GetRequiredService<ISaveTeamService>().SaveAsync(draft);
        Assert.True(result.IsSaved);
    }

    private Task<int> KeptAsync(Scene scene, int teamId) =>
        Households(scene.Church, scene.Church.AdminLoginId).GetRequiredService<IGetKeptStandingAssignmentCountService>().GetAsync(teamId);

    [Fact]
    public async Task Changing_Standing_to_Committee_keeps_the_rows_and_changing_back_returns_the_same_pairings_through_the_page()
    {
        var (scene, households) = await StartAsync(4);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, households[1]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, households[2]);
        var before = await ReadAsCoordinatorAsync(scene);

        await SetTypeAsync(scene, scene.Team, TeamType.Committee);

        await Assert.ThrowsAsync<NotAStandingTeamException>(() => ReadAsCoordinatorAsync(scene));
        Assert.Equal(3, await KeptAsync(scene, scene.Team));

        await SetTypeAsync(scene, scene.Team, TeamType.Standing);

        var after = await ReadAsCoordinatorAsync(scene);
        Assert.Equal(before.Households, after.Households);
        Assert.Equal(before.Caregivers, after.Caregivers);
        Assert.Equal(
            [(scene.Ada, 1), (scene.Ben, 2), (scene.Cara, 0)],
            after.Caregivers.Select(c => (c.CaregiverId, c.HouseholdCount)).ToArray());
        Assert.Equal(1, after.NoCaregiverCount);
        Assert.Equal(3, await KeptAsync(scene, scene.Team));
    }

    [Fact]
    public async Task A_Team_made_Standing_for_the_first_time_reads_every_covered_Household_as_having_no_Caregiver()
    {
        var scene = await SceneAsync();
        var committee = await scene.Church.AddTeamAsync("Visiting", TeamType.Committee, scene.Ada, scene.Ben);
        await AddRuleAsync(scene.Church, "Yearly visit", committee, Unit.Household, 365);
        await AddHouseholdsAsync(scene.Church, 3);
        Assert.Equal(0, await KeptAsync(scene, committee));

        await SetTypeAsync(scene, committee, TeamType.Standing);

        var page = await Households(scene.Church, scene.AdaLogin).GetRequiredService<IGetStandingAssignmentsService>().GetAsync(committee);
        Assert.Equal(3, page.NoCaregiverCount);
        Assert.All(page.Households, h => Assert.Null(h.CaregiverId));
        Assert.All(page.Caregivers, c => Assert.Equal(0, c.HouseholdCount));
    }

    [Fact]
    public async Task The_kept_count_includes_every_Standing_assignment_not_replaced_and_is_for_Admins_only()
    {
        var (scene, households) = await StartAsync(2);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, households[1]);
        await MoveHouseholdAsync(scene.Church, scene.Team, households[1], scene.Cara);
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, personId: (await AddHouseholdAsync(scene.Church, "Quill", "Pat")).Persons[0]);

        Assert.Equal(3, await KeptAsync(scene, scene.Team));
        await Assert.ThrowsAsync<NotPermittedException>(() =>
            Households(scene.Church, scene.AdaLogin).GetRequiredService<IGetKeptStandingAssignmentCountService>().GetAsync(scene.Team));
    }
}
