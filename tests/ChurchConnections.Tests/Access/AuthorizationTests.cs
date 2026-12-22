using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Access;

/// <summary>
/// The authorization questions of ADR 0010, asked of the Processor that every Service calls. Each case is run for a Login
/// whose Role is Viewer unless it says otherwise, to show the answer does not come from the Role.
/// </summary>
public class AuthorizationTests : AccessTest
{
    /// <summary>A church with two Teams, each with a Coordinator and a second Caregiver, and a Login for each Person.</summary>
    private sealed class Scene
    {
        public required Data.TestChurch Church { get; init; }
        public int Elders { get; init; }
        public int Visitors { get; init; }
        public int EldersCoordinator { get; init; }
        public int VisitorsCoordinator { get; init; }
        public int SharedCaregiver { get; init; }
        public int LonelyCaregiver { get; init; }
        public int EldersCoordinatorLogin { get; init; }
        public int VisitorsCoordinatorLogin { get; init; }
        public int SharedCaregiverLogin { get; init; }
        public int LonelyCaregiverLogin { get; init; }
        public int ViewerNoPersonLogin { get; init; }
    }

    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var eldersCoordinator = await church.AddPersonAsync("Olga", "Ashdown");
        var visitorsCoordinator = await church.AddPersonAsync("Pim", "Bramblewood");
        var shared = await church.AddPersonAsync("Quin", "Copperfield");
        var lonely = await church.AddPersonAsync("Rue", "Dunmere");
        var elders = await church.AddTeamAsync("Invented Elders", TeamType.Standing, eldersCoordinator, shared);
        var visitors = await church.AddTeamAsync("Invented Visitors", TeamType.Committee, visitorsCoordinator, shared);
        await church.AddTeamAsync("Invented Lonely Team", TeamType.Committee, lonely);
        return new Scene
        {
            Church = church,
            Elders = elders,
            Visitors = visitors,
            EldersCoordinator = eldersCoordinator,
            VisitorsCoordinator = visitorsCoordinator,
            SharedCaregiver = shared,
            LonelyCaregiver = lonely,
            EldersCoordinatorLogin = await AddLoginAsync(church, "olga@example.org", personId: eldersCoordinator),
            VisitorsCoordinatorLogin = await AddLoginAsync(church, "pim@example.org", personId: visitorsCoordinator),
            SharedCaregiverLogin = await AddLoginAsync(church, "quin@example.org", personId: shared),
            LonelyCaregiverLogin = await AddLoginAsync(church, "rue@example.org", personId: lonely),
            ViewerNoPersonLogin = await AddLoginAsync(church, "plain.viewer@example.org"),
        };
    }

    private IAuthorizeActionProcessor Ask(Scene scene, int? loginId) => As(scene.Church.Id, loginId).GetRequiredService<IAuthorizeActionProcessor>();

    [Fact]
    public async Task Reading_follows_the_Role_and_a_custom_Role_with_only_See_Care_lists_is_refused_everything_else()
    {
        var scene = await SceneAsync();
        var role = await AddCustomRoleAsync(scene.Church, "Care readers", Permission.SeeCareLists);
        var login = await AddLoginAsync(scene.Church, "reader@example.org", roleId: role);
        var ask = Ask(scene, login);

        Assert.True(await ask.MayAsync(Permission.SeeCareLists));
        Assert.False(await ask.MayAsync(Permission.SeeTimelines));
        Assert.False(await ask.MayAsync(Permission.SeeInsights));
        Assert.False(await ask.MayChangeSettingsAsync());
        Assert.False(await ask.MayActForTeamAsync(scene.Elders));
        Assert.False(await ask.MayChangeCircumstanceOrPreferenceAsync());
    }

    [Fact]
    public async Task See_Insights_follows_the_Roles_permission_so_a_custom_Role_may_and_the_Viewer_may_not()
    {
        var scene = await SceneAsync();
        var role = await AddCustomRoleAsync(scene.Church, "Insight readers", Permission.SeeInsights);
        var custom = await AddLoginAsync(scene.Church, "insight@example.org", roleId: role);

        Assert.True(await Ask(scene, custom).MayAsync(Permission.SeeInsights));
        Assert.False(await Ask(scene, scene.ViewerNoPersonLogin).MayAsync(Permission.SeeInsights));
        Assert.True(await Ask(scene, scene.Church.AdminLoginId).MayAsync(Permission.SeeInsights));
    }

    [Fact]
    public async Task A_custom_Role_holding_all_three_permissions_it_may_be_given_is_still_not_an_Admin()
    {
        var scene = await SceneAsync();
        var role = await AddCustomRoleAsync(scene.Church, "Almost admins", Permission.SeeCareLists, Permission.SeeTimelines, Permission.SeeInsights);
        var login = await AddLoginAsync(scene.Church, "almost@example.org", roleId: role);
        var ask = Ask(scene, login);

        Assert.False(await ask.MayChangeSettingsAsync());
        Assert.False(await ask.MayActForTeamAsync(scene.Elders));
        Assert.False(await ask.MayLogConnectionAsync(scene.SharedCaregiver, scene.Elders));
        Assert.False(await ask.MayCorrectConnectionAsync(scene.SharedCaregiver, scene.Elders));
        await Assert.ThrowsAsync<NotPermittedException>(() => ask.RequireChangeSettingsAsync());
    }

    [Fact]
    public async Task A_custom_Role_that_was_given_Change_Settings_in_the_data_is_still_refused_Settings()
    {
        var scene = await SceneAsync();
        var role = await AddCustomRoleAsync(scene.Church, "Wrongly given", Permission.ChangeSettings);
        var login = await AddLoginAsync(scene.Church, "wrong@example.org", roleId: role);

        Assert.False(await Ask(scene, login).MayChangeSettingsAsync());
    }

    [Fact]
    public async Task The_Caregiver_rule_a_Viewer_linked_to_a_Caregiver_logs_and_corrects_their_own_and_not_another()
    {
        var scene = await SceneAsync();
        var ask = Ask(scene, scene.SharedCaregiverLogin);

        Assert.True(await ask.MayLogConnectionAsync(scene.SharedCaregiver, scene.Elders));
        Assert.True(await ask.MayLogConnectionAsync(scene.SharedCaregiver, scene.Visitors));
        Assert.False(await ask.MayLogConnectionAsync(scene.LonelyCaregiver, scene.Elders));
        Assert.True(await ask.MayCorrectConnectionAsync(scene.SharedCaregiver, scene.Elders));
        Assert.False(await ask.MayCorrectConnectionAsync(scene.LonelyCaregiver, scene.Elders));
    }

    [Fact]
    public async Task A_Caregiver_who_coordinates_nothing_is_refused_all_of_the_Team_actions_on_their_own_Team()
    {
        var scene = await SceneAsync();
        var ask = Ask(scene, scene.SharedCaregiverLogin);

        Assert.False(await ask.MayActForTeamAsync(scene.Elders));
        Assert.False(await ask.MayActForTeamAsync(scene.Visitors));
    }

    [Fact]
    public async Task A_Coordinator_may_act_for_their_Team_and_is_refused_on_a_Team_they_do_not_coordinate_even_as_a_Caregiver_there()
    {
        var scene = await SceneAsync();
        var ask = Ask(scene, scene.EldersCoordinatorLogin);

        Assert.True(await ask.MayActForTeamAsync(scene.Elders));
        Assert.False(await ask.MayActForTeamAsync(scene.Visitors));
        await Assert.ThrowsAsync<NotPermittedException>(() => ask.RequireActForTeamAsync(scene.Visitors));

        // A Caregiver of both Teams who coordinates the first only.
        await using (var context = scene.Church.Context())
        {
            var visitors = context.Teams.Single(t => t.Id == scene.Visitors);
            visitors.CoordinatorId = scene.VisitorsCoordinator;
            await context.SaveChangesAsync();
        }

        Assert.False(await Ask(scene, scene.SharedCaregiverLogin).MayActForTeamAsync(scene.Visitors));
    }

    [Fact]
    public async Task A_Person_who_coordinates_two_Teams_may_act_on_both_and_is_refused_on_a_third()
    {
        var scene = await SceneAsync();
        var both = await scene.Church.AddPersonAsync("Sol", "Evergreen");
        var first = await scene.Church.AddTeamAsync("Invented First", TeamType.Committee, both);
        var second = await scene.Church.AddTeamAsync("Invented Second", TeamType.Committee, both);
        var login = await AddLoginAsync(scene.Church, "sol@example.org", personId: both);
        var ask = Ask(scene, login);

        Assert.True(await ask.MayActForTeamAsync(first));
        Assert.True(await ask.MayActForTeamAsync(second));
        Assert.False(await ask.MayActForTeamAsync(scene.Elders));
    }

    [Fact]
    public async Task A_Coordinator_logs_on_behalf_of_a_Caregiver_on_their_Team_for_that_Team_only()
    {
        var scene = await SceneAsync();
        var ask = Ask(scene, scene.EldersCoordinatorLogin);

        Assert.True(await ask.MayLogConnectionAsync(scene.SharedCaregiver, scene.Elders));
        // The Caregiver is on both Teams, but the Connection is for a Team this Coordinator does not coordinate.
        Assert.False(await ask.MayLogConnectionAsync(scene.SharedCaregiver, scene.Visitors));
        // A Caregiver who is on no Team this Coordinator coordinates.
        Assert.False(await ask.MayLogConnectionAsync(scene.LonelyCaregiver, scene.Elders));
    }

    [Fact]
    public async Task A_Coordinator_corrects_what_was_made_for_their_Team_and_not_for_another_even_by_a_shared_Caregiver()
    {
        var scene = await SceneAsync();

        Assert.True(await Ask(scene, scene.EldersCoordinatorLogin).MayCorrectConnectionAsync(scene.SharedCaregiver, scene.Elders));
        Assert.False(await Ask(scene, scene.VisitorsCoordinatorLogin).MayCorrectConnectionAsync(scene.SharedCaregiver, scene.Elders));
        Assert.True(await Ask(scene, scene.VisitorsCoordinatorLogin).MayCorrectConnectionAsync(scene.SharedCaregiver, scene.Visitors));
    }

    [Fact]
    public async Task A_Connection_made_for_a_Team_by_a_Caregiver_who_is_not_on_it_is_within_that_Coordinators_reach()
    {
        var scene = await SceneAsync();

        Assert.True(await Ask(scene, scene.EldersCoordinatorLogin).MayCorrectConnectionAsync(scene.LonelyCaregiver, scene.Elders));
        Assert.False(await Ask(scene, scene.VisitorsCoordinatorLogin).MayCorrectConnectionAsync(scene.LonelyCaregiver, scene.Elders));
    }

    [Fact]
    public async Task A_Coordinator_of_any_Team_may_change_Circumstances_and_Preference_and_a_Viewer_who_coordinates_nothing_may_not()
    {
        var scene = await SceneAsync();

        Assert.True(await Ask(scene, scene.VisitorsCoordinatorLogin).MayChangeCircumstanceOrPreferenceAsync());
        Assert.False(await Ask(scene, scene.SharedCaregiverLogin).MayChangeCircumstanceOrPreferenceAsync());
        Assert.False(await Ask(scene, scene.ViewerNoPersonLogin).MayChangeCircumstanceOrPreferenceAsync());
        Assert.True(await Ask(scene, scene.Church.AdminLoginId).MayChangeCircumstanceOrPreferenceAsync());
    }

    [Fact]
    public async Task Settings_Import_and_Membership_status_are_the_Admins_and_coordinating_a_Team_gives_none_of_them()
    {
        var scene = await SceneAsync();

        Assert.True(await Ask(scene, scene.Church.AdminLoginId).MayChangeSettingsAsync());
        Assert.False(await Ask(scene, scene.EldersCoordinatorLogin).MayChangeSettingsAsync());
        Assert.False(await Ask(scene, scene.EldersCoordinatorLogin).MayAsync(Permission.SeeInsights));
        Assert.False(await Ask(scene, scene.ViewerNoPersonLogin).MayChangeSettingsAsync());
    }

    [Fact]
    public async Task A_Login_with_no_linked_Person_and_the_Viewer_Role_is_refused_every_action_that_changes_anything()
    {
        var scene = await SceneAsync();
        var ask = Ask(scene, scene.ViewerNoPersonLogin);

        Assert.False(await ask.MayChangeSettingsAsync());
        Assert.False(await ask.MayActForTeamAsync(scene.Elders));
        Assert.False(await ask.MayLogConnectionAsync(scene.SharedCaregiver, scene.Elders));
        Assert.False(await ask.MayCorrectConnectionAsync(scene.SharedCaregiver, scene.Elders));
        Assert.False(await ask.MayChangeCircumstanceOrPreferenceAsync());
    }

    [Fact]
    public async Task An_Admin_with_no_linked_Person_is_allowed_every_one_of_these_on_every_Team()
    {
        var scene = await SceneAsync();
        var ask = Ask(scene, scene.Church.AdminLoginId);

        foreach (var team in new[] { scene.Elders, scene.Visitors })
        {
            Assert.True(await ask.MayActForTeamAsync(team));
            Assert.True(await ask.MayLogConnectionAsync(scene.LonelyCaregiver, team));
            Assert.True(await ask.MayCorrectConnectionAsync(scene.LonelyCaregiver, team));
        }
    }

    [Fact]
    public async Task When_the_Teams_Coordinator_changes_the_earlier_one_is_refused_and_the_new_one_allowed_at_the_next_call()
    {
        var scene = await SceneAsync();
        Assert.True(await Ask(scene, scene.EldersCoordinatorLogin).MayActForTeamAsync(scene.Elders));
        Assert.False(await Ask(scene, scene.SharedCaregiverLogin).MayActForTeamAsync(scene.Elders));

        await using (var context = scene.Church.Context())
        {
            context.Teams.Single(t => t.Id == scene.Elders).CoordinatorId = scene.SharedCaregiver;
            await context.SaveChangesAsync();
        }

        Assert.False(await Ask(scene, scene.EldersCoordinatorLogin).MayActForTeamAsync(scene.Elders));
        Assert.True(await Ask(scene, scene.SharedCaregiverLogin).MayActForTeamAsync(scene.Elders));
    }

    [Fact]
    public async Task A_removed_Login_is_refused_everything_whatever_Team_its_Person_coordinates()
    {
        var scene = await SceneAsync();
        await AsAdmin(scene.Church).GetRequiredService<IRemoveLoginService>().RemoveAsync(scene.EldersCoordinatorLogin);
        var ask = Ask(scene, scene.EldersCoordinatorLogin);

        Assert.False(await ask.MayActForTeamAsync(scene.Elders));
        Assert.False(await ask.MayAsync(Permission.SeeCareLists));
        Assert.False(await ask.MayCorrectConnectionAsync(scene.EldersCoordinator, scene.Elders));
    }

    [Fact]
    public async Task With_no_current_Login_every_question_is_refused_and_the_Require_form_throws()
    {
        var scene = await SceneAsync();
        var ask = Ask(scene, null);

        Assert.False(await ask.MayAsync(Permission.SeeCareLists));
        Assert.False(await ask.MayChangeSettingsAsync());
        Assert.False(await ask.MayActForTeamAsync(scene.Elders));
        Assert.False(await ask.MayLogConnectionAsync(scene.SharedCaregiver, scene.Elders));
        await Assert.ThrowsAsync<NotPermittedException>(() => ask.RequireAsync(Permission.SeeCareLists));
        await Assert.ThrowsAsync<NotPermittedException>(() => ask.RequireCorrectConnectionAsync(scene.SharedCaregiver, scene.Elders));
        await Assert.ThrowsAsync<NotPermittedException>(() => ask.RequireChangeCircumstanceOrPreferenceAsync());
        await Assert.ThrowsAsync<NotPermittedException>(() => ask.RequireLogConnectionAsync(scene.SharedCaregiver, scene.Elders));
    }
}
