using ChurchConnections.Abstractions.Households;
using ChurchConnections.Abstractions.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Households;

/// <summary>Only the Team's Coordinator and Admins may read or change a Standing Team's Households; the position decides, never the Role.</summary>
public class StandingAssignmentsAuthorizationTests : HouseholdsTest
{
    private async Task<(Scene Scene, int[] Households)> StartAsync()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        return (scene, await AddHouseholdsAsync(scene.Church, 2));
    }

    private async Task AssertRefusedAsync(Scene scene, int loginId, int[] households)
    {
        var scope = Households(scene.Church, loginId);
        await Assert.ThrowsAsync<NotPermittedException>(() => scope.GetRequiredService<IGetStandingAssignmentsService>().GetAsync(scene.Team));
        await Assert.ThrowsAsync<NotPermittedException>(() => scope.GetRequiredService<IProposeStandingAssignmentsService>().ProposeGivingOutAsync(scene.Team));
        await Assert.ThrowsAsync<NotPermittedException>(() => scope.GetRequiredService<IProposeStandingAssignmentsService>().SuggestAsync(scene.Team, households[0]));
        await Assert.ThrowsAsync<NotPermittedException>(() =>
            scope.GetRequiredService<IChangeStandingAssignmentsService>().ChangeAsync(scene.Team, [new StandingChange(households[0], null, scene.Ben)]));
    }

    private async Task AssertAllowedAsync(Scene scene, int loginId, int[] households)
    {
        var scope = Households(scene.Church, loginId);
        Assert.Equal(2, (await scope.GetRequiredService<IGetStandingAssignmentsService>().GetAsync(scene.Team)).Households.Count);
        Assert.Equal(2, (await scope.GetRequiredService<IProposeStandingAssignmentsService>().ProposeGivingOutAsync(scene.Team)).Moves.Count);
        var changed = await scope.GetRequiredService<IChangeStandingAssignmentsService>().ChangeAsync(scene.Team, [new StandingChange(households[0], null, scene.Ben)]);
        Assert.Equal(StandingChangeOutcome.Applied, changed.Outcome);
        await scope.GetRequiredService<IChangeStandingAssignmentsService>().ChangeAsync(scene.Team, changed.Previous.ToArray());
    }

    [Fact]
    public async Task The_Teams_Coordinator_succeeds_even_though_their_Login_has_only_the_Viewer_Role()
    {
        var (scene, households) = await StartAsync();

        await AssertAllowedAsync(scene, scene.AdaLogin, households);
    }

    [Fact]
    public async Task An_Admin_succeeds_on_any_Standing_Team()
    {
        var (scene, households) = await StartAsync();

        await AssertAllowedAsync(scene, scene.Church.AdminLoginId, households);
    }

    [Fact]
    public async Task A_Coordinator_whose_Login_has_a_custom_Role_that_grants_nothing_succeeds()
    {
        var (scene, households) = await StartAsync();
        var eve = await scene.Church.AddPersonAsync("Eve", "Stonebridge", status: "Inactive");
        var eveTeam = await scene.Church.AddTeamAsync("Eve's Elders", TeamType.Standing, eve);
        await AddRuleAsync(scene.Church, "Yearly visit", eveTeam, Unit.Household, 365);
        var role = await AddCustomRoleAsync(scene.Church, "Helper");
        var login = await AddLoginAsync(scene.Church, "eve@example.org", personId: eve, roleId: role);

        var page = await Households(scene.Church, login).GetRequiredService<IGetStandingAssignmentsService>().GetAsync(eveTeam);

        Assert.Equal(households.Length, page.Households.Count);
    }

    [Fact]
    public async Task A_Caregiver_who_is_not_the_Coordinator_is_refused_on_read_and_change()
    {
        var (scene, households) = await StartAsync();

        await AssertRefusedAsync(scene, scene.BenLogin, households);
        await AssertRefusedAsync(scene, scene.CaraViewerLogin, households);
    }

    [Fact]
    public async Task A_Viewer_who_coordinates_nothing_is_refused()
    {
        var (scene, households) = await StartAsync();

        await AssertRefusedAsync(scene, scene.OutsiderLogin, households);
    }

    [Fact]
    public async Task The_Coordinator_of_a_different_Team_is_refused()
    {
        var (scene, households) = await StartAsync();

        await AssertRefusedAsync(scene, scene.OtherCoordinatorLogin, households);
    }

    [Fact]
    public async Task A_Person_who_coordinates_two_Standing_Teams_can_change_each()
    {
        var scene = await SceneAsync();
        var fay = await scene.Church.AddPersonAsync("Fay", "Ridgeway", status: "Inactive");
        var first = await scene.Church.AddTeamAsync("First Elders", TeamType.Standing, fay, scene.Ada);
        var second = await scene.Church.AddTeamAsync("Second Elders", TeamType.Standing, fay, scene.Ben);
        await AddRuleAsync(scene.Church, "Yearly visit", first, Unit.Household, 365);
        await AddRuleAsync(scene.Church, "Yearly visit", second, Unit.Household, 365);
        var household = (await AddHouseholdsAsync(scene.Church, 1))[0];
        var login = await AddLoginAsync(scene.Church, "fay@example.org", personId: fay);
        var change = Households(scene.Church, login).GetRequiredService<IChangeStandingAssignmentsService>();

        Assert.Equal(StandingChangeOutcome.Applied, (await change.ChangeAsync(first, [new StandingChange(household, null, scene.Ada)])).Outcome);
        Assert.Equal(StandingChangeOutcome.Applied, (await change.ChangeAsync(second, [new StandingChange(household, null, scene.Ben)])).Outcome);

        // One Household, a different Caregiver on each Team; changing one did not touch the other.
        Assert.Equal(scene.Ada, await HolderAsync(scene.Church, first, household));
        Assert.Equal(scene.Ben, await HolderAsync(scene.Church, second, household));
    }

    [Fact]
    public async Task Nobody_signed_in_is_refused()
    {
        var (scene, households) = await StartAsync();
        var anonymous = Households(scene.Church, null);

        await Assert.ThrowsAsync<NotPermittedException>(() => anonymous.GetRequiredService<IGetStandingAssignmentsService>().GetAsync(scene.Team));
        await Assert.ThrowsAsync<NotPermittedException>(() =>
            anonymous.GetRequiredService<IChangeStandingAssignmentsService>().ChangeAsync(scene.Team, [new StandingChange(households[0], null, scene.Ben)]));
    }
}
