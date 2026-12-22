using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Shell;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Access;

/// <summary>What the current-user Service says about the signed-in Login: Role, permissions, Person and Teams.</summary>
public class CurrentUserTests : AccessTest
{
    private static Task<CurrentUser> UserAsync(IServiceProvider scope) => scope.GetRequiredService<IGetCurrentUserService>().GetAsync();

    [Fact]
    public async Task Admin_has_every_permission_and_Viewer_has_the_two_it_reads_with()
    {
        var church = await NewChurchAsync();
        var viewerLogin = await AddLoginAsync(church, "viewer@example.org");

        var admin = await UserAsync(AsAdmin(church));
        var viewer = await UserAsync(As(church.Id, viewerLogin));

        Assert.True(admin.IsAdmin);
        Assert.Equal([Permission.SeeCareLists, Permission.SeeTimelines, Permission.SeeInsights, Permission.ChangeSettings], admin.Permissions);
        Assert.True(admin.CanSeeInsights);
        Assert.True(admin.CanSeeSettings);
        Assert.False(viewer.IsAdmin);
        Assert.Equal([Permission.SeeCareLists, Permission.SeeTimelines], viewer.Permissions);
        Assert.False(viewer.CanSeeInsights);
        Assert.False(viewer.CanSeeSettings);
        Assert.Equal("Viewer", viewer.RoleName);
    }

    [Fact]
    public async Task A_new_church_has_no_Coordinator_Role()
    {
        var church = await NewChurchAsync();
        await using var context = church.Context();

        Assert.DoesNotContain(await context.Roles.ToListAsync(), r => r.Name.Contains("Coordinator", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task A_custom_Role_returns_exactly_its_chosen_permissions()
    {
        var church = await NewChurchAsync();
        var role = await AddCustomRoleAsync(church, "Leaders", Permission.SeeCareLists, Permission.SeeInsights);
        var login = await AddLoginAsync(church, "leader@example.org", roleId: role);

        var user = await UserAsync(As(church.Id, login));

        Assert.Equal([Permission.SeeCareLists, Permission.SeeInsights], user.Permissions);
        Assert.Equal("Leaders", user.RoleName);
        Assert.False(user.IsAdmin);
        Assert.True(user.CanSeeInsights);
    }

    [Fact]
    public async Task A_Person_who_is_a_Caregiver_on_two_Teams_and_Coordinator_of_one_returns_those_Teams()
    {
        var church = await NewChurchAsync();
        var person = await church.AddPersonAsync("Hana", "Pinecrest");
        var other = await church.AddPersonAsync("Ivo", "Reedmoor");
        var coordinated = await church.AddTeamAsync("Hospital Team", TeamType.Committee, person);
        var onlyCaregiver = await church.AddTeamAsync("Meal Team", TeamType.Committee, other, person);
        var login = await AddLoginAsync(church, "hana@example.org", personId: person);

        var user = await UserAsync(As(church.Id, login));

        Assert.Equal(person, user.PersonId);
        Assert.Equal("Hana Pinecrest", user.DisplayName);
        Assert.Equal(new[] { coordinated, onlyCaregiver }.Order(), user.CaregiverTeamIds);
        Assert.Equal([coordinated], user.CoordinatedTeamIds);
    }

    [Fact]
    public async Task A_Person_who_coordinates_two_Teams_returns_both_as_coordinated()
    {
        var church = await NewChurchAsync();
        var person = await church.AddPersonAsync("Jon", "Thistledown");
        var first = await church.AddTeamAsync("Card Team", TeamType.Committee, person);
        var second = await church.AddTeamAsync("Call Team", TeamType.Committee, person);
        var login = await AddLoginAsync(church, "jon@example.org", personId: person);

        var user = await UserAsync(As(church.Id, login));

        Assert.Equal(new[] { first, second }.Order(), user.CoordinatedTeamIds);
    }

    [Fact]
    public async Task After_an_Admin_makes_another_Caregiver_the_Coordinator_the_earlier_one_loses_the_Team_at_the_next_call()
    {
        var church = await NewChurchAsync();
        var earlier = await church.AddPersonAsync("Kit", "Marshgate");
        var later = await church.AddPersonAsync("Lou", "Fernwick");
        var team = await church.AddTeamAsync("Welcome Team", TeamType.Committee, earlier, later);
        var earlierLogin = await AddLoginAsync(church, "kit@example.org", personId: earlier);
        var laterLogin = await AddLoginAsync(church, "lou@example.org", personId: later);
        Assert.Equal([team], (await UserAsync(As(church.Id, earlierLogin))).CoordinatedTeamIds);

        await using (var context = church.Context())
        {
            (await context.Teams.SingleAsync(t => t.Id == team)).CoordinatorId = later;
            await context.SaveChangesAsync();
        }

        Assert.Empty((await UserAsync(As(church.Id, earlierLogin))).CoordinatedTeamIds);
        Assert.Equal([team], (await UserAsync(As(church.Id, laterLogin))).CoordinatedTeamIds);
    }

    [Fact]
    public async Task A_Login_with_no_linked_Person_has_no_Person_and_no_Teams_and_nothing_fails()
    {
        var church = await NewChurchAsync();

        var user = await UserAsync(AsAdmin(church));

        Assert.Null(user.PersonId);
        Assert.Empty(user.CaregiverTeamIds);
        Assert.Empty(user.CoordinatedTeamIds);
        Assert.Equal("admin@example.org", user.DisplayName);
        Assert.True(user.CanActForTeam(12345));
    }

    [Fact]
    public async Task With_no_current_Login_the_Service_refuses()
    {
        var church = await NewChurchAsync();

        await Assert.ThrowsAsync<NotPermittedException>(() => UserAsync(As(church.Id, null)));
        await Assert.ThrowsAsync<NotPermittedException>(() => UserAsync(AsNobody()));
    }

    [Fact]
    public async Task A_Login_that_is_not_in_the_current_church_is_not_a_current_user()
    {
        var first = await NewChurchAsync();
        var second = await NewChurchAsync("Second Invented Church");

        await Assert.ThrowsAsync<NotPermittedException>(() => UserAsync(As(second.Id, first.AdminLoginId)));
    }

    [Fact]
    public async Task A_Coordinator_is_offered_the_Team_actions_on_their_Team_and_no_other()
    {
        var church = await NewChurchAsync();
        var person = await church.AddPersonAsync("Mae", "Cloverfield");
        var mine = await church.AddTeamAsync("My Team", TeamType.Committee, person);
        var theirs = await church.AddTeamAsync("Their Team", TeamType.Committee, await church.AddPersonAsync("Ned", "Brackenridge"), person);
        var login = await AddLoginAsync(church, "mae@example.org", personId: person);

        var user = await UserAsync(As(church.Id, login));

        Assert.True(user.CanActForTeam(mine));
        Assert.False(user.CanActForTeam(theirs));
    }
}
