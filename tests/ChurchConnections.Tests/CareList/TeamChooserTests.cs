using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.CareList;

/// <summary>What the Team chooser says to each signed-in user.</summary>
public class TeamChooserTests : CareListTest
{
    private sealed record Scene(Data.TestChurch Church, int Committee, int Standing, int Coordinator, int Caregiver, int Outsider, int CoordinatorLogin, int CaregiverLogin, int OutsiderLogin, int ViewerLogin);

    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var coordinator = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var caregiver = await church.AddPersonAsync("Ben", "Yarrowby", status: "Inactive");
        var outsider = await church.AddPersonAsync("Cora", "Zellmoor", status: "Inactive");
        var committee = await church.AddTeamAsync("Test Committee", TeamType.Committee, coordinator, caregiver);
        var standing = await church.AddTeamAsync("Test Aardvark Standing", TeamType.Standing, caregiver);
        return new Scene(church, committee, standing, coordinator, caregiver, outsider,
            await AddLoginAsync(church, "ada@example.org", personId: coordinator),
            await AddLoginAsync(church, "ben@example.org", personId: caregiver),
            await AddLoginAsync(church, "cora@example.org", personId: outsider),
            await AddLoginAsync(church, "viewer@example.org"));
    }

    private static Task<CareListTeamChooser> ChooserAsync(IServiceProvider scope) => scope.GetRequiredService<IGetCareListTeamsService>().GetAsync();

    private static CareListTeamCard Find(CareListTeamChooser chooser, string name) => chooser.YourTeams.Concat(chooser.OtherTeams).Single(t => t.Name == name);

    [Fact]
    public async Task A_Team_the_user_coordinates_and_a_Team_they_are_a_Caregiver_on_are_theirs_and_the_rest_are_not()
    {
        var scene = await SceneAsync();
        var chooser = await ChooserAsync(Call(scene.Church, scene.CaregiverLogin));

        Assert.Equal(["Test Aardvark Standing", "Test Committee"], chooser.YourTeams.Select(t => t.Name).Order().ToArray());
        Assert.DoesNotContain(chooser.OtherTeams, t => t.Name.StartsWith("Test "));
        Assert.Contains(chooser.OtherTeams, t => t.Name == "Elders");

        var coordinator = await ChooserAsync(Call(scene.Church, scene.CoordinatorLogin));
        Assert.True(Find(coordinator, "Test Committee").IsCoordinator);
        Assert.True(Find(chooser, "Test Committee").IsCaregiver);
        Assert.False(Find(chooser, "Test Committee").IsCoordinator);
        Assert.False(Find(coordinator, "Test Aardvark Standing").IsYours);
    }

    [Fact]
    public async Task A_user_on_no_Team_has_no_Your_Teams_and_still_sees_every_other_Team()
    {
        var scene = await SceneAsync();
        var chooser = await ChooserAsync(Call(scene.Church, scene.ViewerLogin));

        Assert.Empty(chooser.YourTeams);
        Assert.Contains(chooser.OtherTeams, t => t.Name == "Test Committee");
        Assert.Contains(chooser.OtherTeams, t => t.Name == "Test Aardvark Standing");
    }

    [Fact]
    public async Task A_card_names_the_Coordinator_the_Caregiver_count_and_the_Team_type_whatever_its_Rules_say()
    {
        var scene = await SceneAsync();
        // A Standing Team with a Rule that has no one going still routes by its own type.
        await AddRuleAsync(scene.Church, "Standing rule", scene.Standing);
        var chooser = await ChooserAsync(Call(scene.Church, scene.OutsiderLogin));

        var committee = Find(chooser, "Test Committee");
        Assert.Equal("Ada Wrenfield", committee.CoordinatorName);
        Assert.Equal(2, committee.CaregiverCount);
        Assert.Equal(TeamType.Committee, committee.Type);
        Assert.Equal(TeamType.Standing, Find(chooser, "Test Aardvark Standing").Type);
    }

    [Fact]
    public async Task Counts_match_the_rows_and_no_one_going_counts_only_due_rows_without_an_Assignment()
    {
        var scene = await SceneAsync();
        var rule = await AddRuleAsync(scene.Church, "Monthly visit", scene.Committee);
        var overdue = await scene.Church.AddPersonAsync("Dina", "Overdale");
        var dueSoon = await scene.Church.AddPersonAsync("Eli", "Duesby");
        var current = await scene.Church.AddPersonAsync("Fay", "Currenton");
        await scene.Church.AddConnectionAsync(scene.Caregiver, scene.Committee, Today.AddDays(-45), overdue);
        await scene.Church.AddConnectionAsync(scene.Caregiver, scene.Committee, Today.AddDays(-25), dueSoon);
        await scene.Church.AddConnectionAsync(scene.Caregiver, scene.Committee, Today.AddDays(-3), current);
        await AddNeedAsync(scene.Church, current, scene.Committee, "Would welcome a call");

        var before = Find(await ChooserAsync(Call(scene.Church, scene.ViewerLogin)), "Test Committee");
        Assert.Equal((1, 1, 1, 1, 3), (before.NeedCount, before.OverdueCount, before.DueSoonCount, before.CurrentCount, before.NoOneGoingCount));

        await Call(scene.Church, scene.CoordinatorLogin).GetRequiredService<IMakeAssignmentService>()
            .MakeAsync(scene.Committee, new CareRowTarget(rule, overdue, null, null), scene.Caregiver);

        var after = Find(await ChooserAsync(Call(scene.Church, scene.ViewerLogin)), "Test Committee");
        Assert.Equal(2, after.NoOneGoingCount);
        Assert.Equal(1, after.CurrentCount);
    }

    [Fact]
    public async Task Within_a_section_the_Team_needing_the_most_attention_is_first()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Committee);
        var quiet = await scene.Church.AddPersonAsync("Gus", "Quietly");
        var late1 = await scene.Church.AddPersonAsync("Hal", "Latewood");
        var late2 = await scene.Church.AddPersonAsync("Ida", "Lateford");
        await scene.Church.AddConnectionAsync(scene.Caregiver, scene.Committee, Today.AddDays(-3), quiet);
        await scene.Church.AddConnectionAsync(scene.Caregiver, scene.Committee, Today.AddDays(-50), late1);
        await scene.Church.AddConnectionAsync(scene.Caregiver, scene.Committee, Today.AddDays(-60), late2);

        var chooser = await ChooserAsync(Call(scene.Church, scene.CaregiverLogin));

        Assert.Equal(["Test Committee", "Test Aardvark Standing"], chooser.YourTeams.Select(t => t.Name).ToArray());
    }

    [Fact]
    public async Task Another_churchs_Teams_never_appear()
    {
        var scene = await SceneAsync();
        var other = await NewChurchAsync("Second Invented Church");
        await other.AddTeamAsync("Foreign Team", TeamType.Committee);

        var chooser = await ChooserAsync(Call(scene.Church, scene.ViewerLogin));

        Assert.DoesNotContain(chooser.YourTeams.Concat(chooser.OtherTeams), t => t.Name == "Foreign Team");
    }

    [Fact]
    public async Task A_Role_without_See_Care_lists_is_refused()
    {
        var scene = await SceneAsync();
        var role = await AddCustomRoleAsync(scene.Church, "Insight only", Permission.SeeInsights);
        var login = await AddLoginAsync(scene.Church, "insight@example.org", roleId: role);

        await Assert.ThrowsAsync<NotPermittedException>(() => ChooserAsync(Call(scene.Church, login)));
    }
}
