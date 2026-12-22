using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Tests.MyVisits;

/// <summary>What each kind of caller is told they may do on My visits. The checks themselves are inside Domain.</summary>
public class MyVisitsPermissionsTests : MyVisitsTest
{
    private async Task<(bool Assign, bool LogOthers, bool LogOwn)> AsAsync(Scene scene, int loginId)
    {
        var visits = await GetAsync(scene, loginId);
        return (visits.MayAssign, visits.MayLogForOthers, visits.MayLogOwn);
    }

    [Fact]
    public async Task The_Teams_Coordinator_may_assign_and_log_for_others_whatever_their_Role_and_may_log_their_own()
    {
        var scene = await SceneAsync();

        Assert.Equal((true, true, true), await AsAsync(scene, scene.AdaLogin));
    }

    [Fact]
    public async Task An_Admin_may_assign_and_log_for_others_but_has_no_list_of_their_own_unless_a_Caregiver_on_the_Team()
    {
        var scene = await SceneAsync();

        Assert.Equal((true, true, false), await AsAsync(scene, scene.Church.AdminLoginId));
    }

    [Fact]
    public async Task Another_Caregiver_on_the_Team_may_log_their_own_but_not_assign_or_log_for_others_and_still_reads_the_others_rows()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        var (quills, _) = await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, quills);

        Assert.Equal((false, false, true), await AsAsync(scene, scene.BenLogin));
        var visits = await GetAsync(scene, scene.BenLogin);
        Assert.Single(visits.Others.Single(o => o.CaregiverId == scene.Ada).Rows);
    }

    [Fact]
    public async Task A_Caregiver_whose_Role_is_Viewer_may_still_log_their_own()
    {
        var scene = await SceneAsync();

        Assert.Equal((false, false, true), await AsAsync(scene, scene.CaraViewerLogin));
    }

    [Fact]
    public async Task The_Coordinator_of_another_Team_and_a_Viewer_who_is_not_a_Caregiver_here_may_do_none_of_them()
    {
        var scene = await SceneAsync();

        Assert.Equal((false, false, false), await AsAsync(scene, scene.OtherCoordinatorLogin));
        Assert.Equal((false, false, false), await AsAsync(scene, scene.OutsiderLogin));
    }

    [Fact]
    public async Task A_Login_whose_Role_may_not_see_Care_lists_is_refused()
    {
        var scene = await SceneAsync();
        var roleId = await AddCustomRoleAsync(scene.Church, "Timelines only", Permission.SeeTimelines);
        var login = await AddLoginAsync(scene.Church, "timelines@example.org", roleId: roleId);

        await Assert.ThrowsAsync<NotPermittedException>(() => GetAsync(scene, login));
    }
}
