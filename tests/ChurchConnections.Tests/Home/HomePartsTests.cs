using ChurchConnections.Abstractions.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Home;

/// <summary>Which parts of Home a user has: the position and the Role decide, and a part a user should not have is absent.</summary>
public class HomePartsTests : HomeTest
{
    [Fact]
    public async Task A_user_who_is_only_a_Caregiver_gets_To_see_and_no_To_decide_part_at_all()
    {
        var church = await NewChurchAsync();
        var coordinator = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var caregiver = await church.AddPersonAsync("Ben", "Yarrowby", status: "Inactive");
        await church.AddTeamAsync("Test Committee", TeamType.Committee, coordinator, caregiver);

        var home = await HomeAsync(church, await LoginForAsync(church, caregiver));

        Assert.NotNull(home.ToSee);
        Assert.Null(home.ToDecide);
        Assert.Equal("Ben", home.Greeting.FirstName);
        Assert.Equal(["Test Committee"], home.Greeting.CaregiverTeams.Select(t => t.Name));
        Assert.Empty(home.Greeting.CoordinatedTeams);
        Assert.Equal(new DateOnly(2026, 12, 20), home.Greeting.Today);
    }

    [Fact]
    public async Task A_Coordinator_who_is_not_an_Admin_gets_To_decide_with_no_Import_part()
    {
        var church = await NewChurchAsync();
        var coordinator = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        await church.AddTeamAsync("Test Committee", TeamType.Committee, coordinator);

        var home = await HomeAsync(church, await LoginForAsync(church, coordinator));

        Assert.NotNull(home.ToDecide);
        Assert.Null(home.ToDecide.Import);
        Assert.Equal(["Test Committee"], home.Greeting.CoordinatedTeams.Select(t => t.Name));
    }

    [Fact]
    public async Task A_user_whose_Role_is_Viewer_and_who_coordinates_a_Team_gets_To_decide_for_that_Team_because_the_position_decides()
    {
        var church = await NewChurchAsync();
        var coordinator = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        await church.AddTeamAsync("Test Committee", TeamType.Committee, coordinator);

        var home = await HomeAsync(church, await LoginForAsync(church, coordinator, "Viewer"));

        Assert.Equal(["Test Committee"], home.ToDecide!.Teams.Select(t => t.Team.Name));
    }

    [Fact]
    public async Task A_user_on_no_Team_who_coordinates_none_gets_neither_part()
    {
        var church = await NewChurchAsync();
        var outsider = await church.AddPersonAsync("Cora", "Zellmoor", status: "Inactive");

        var linked = await HomeAsync(church, await LoginForAsync(church, outsider));
        var unlinked = await HomeAsync(church, await AddLoginAsync(church, "viewer@example.org"));

        Assert.Null(linked.ToSee);
        Assert.Null(linked.ToDecide);
        Assert.Null(unlinked.ToSee);
        Assert.Null(unlinked.ToDecide);
        Assert.Equal("Cora", linked.Greeting.FirstName);
        Assert.Null(unlinked.Greeting.FirstName);
    }

    [Fact]
    public async Task An_Admin_who_is_a_Caregiver_on_no_Team_gets_To_decide_with_every_Team_and_no_To_see()
    {
        var church = await NewChurchAsync();
        var coordinator = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        await church.AddTeamAsync("Test Committee", TeamType.Committee, coordinator);
        await church.AddTeamAsync("Test Standing", TeamType.Standing, coordinator);

        var home = await HomeAsAdminAsync(church);

        Assert.Null(home.ToSee);
        Assert.NotNull(home.ToDecide!.Import);
        var everyTeam = (await HomeNamesAsync(church)).Order().ToArray();
        Assert.Equal(everyTeam, home.ToDecide.Teams.Select(t => t.Team.Name).Order().ToArray());
        Assert.Contains("Test Committee", everyTeam);
        Assert.Contains("Elders", everyTeam);
    }

    [Fact]
    public async Task A_Coordinator_of_two_Teams_gets_one_entry_per_Team_and_none_for_a_Team_they_do_not_coordinate()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var ben = await church.AddPersonAsync("Ben", "Yarrowby", status: "Inactive");
        await church.AddTeamAsync("Test Committee", TeamType.Committee, ada, ben);
        await church.AddTeamAsync("Test Standing", TeamType.Standing, ada);
        await church.AddTeamAsync("Test Other", TeamType.Committee, ben);

        var home = await HomeAsync(church, await LoginForAsync(church, ada));

        Assert.Equal(["Test Committee", "Test Standing"], home.ToDecide!.Teams.Select(t => t.Team.Name).Order());
        Assert.Equal(TeamType.Standing, home.ToDecide.Teams.Single(t => t.Team.Name == "Test Standing").Team.Type);
        Assert.DoesNotContain(home.ToDecide.Teams, t => t.Team.Name == "Test Other");
    }

    private async Task<List<string>> HomeNamesAsync(Data.TestChurch church)
    {
        await using var context = church.Context();
        return await context.Teams.AsNoTracking().Select(t => t.Name).ToListAsync();
    }
}
