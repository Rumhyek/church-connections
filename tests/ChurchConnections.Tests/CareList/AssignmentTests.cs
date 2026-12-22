using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.CareList;

/// <summary>Making and clearing Assignments on a Committee Team's Care list, and who may.</summary>
public class AssignmentTests : CareListTest
{
    private sealed record Scene(
        TestChurch Church, int Team, int Rule, int Person, int Ada, int Ben, int Cara, int Outsider,
        int AdaLogin, int BenLogin, int ViewerLogin, int OtherCoordinatorLogin)
    {
        public CareRowTarget Target => new(Rule, Person, null, null);
    }

    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var ben = await church.AddPersonAsync("Ben", "Yarrowby", status: "Inactive");
        var cara = await church.AddPersonAsync("Cara", "Zellmoor", status: "Inactive");
        var dev = await church.AddPersonAsync("Dev", "Quillham", status: "Inactive");
        var outsider = await church.AddPersonAsync("Eve", "Notonteam", status: "Inactive");
        var team = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada, ben, cara);
        await church.AddTeamAsync("Other Committee", TeamType.Committee, dev);
        var rule = await AddRuleAsync(church, "Monthly visit", team);
        var person = await church.AddPersonAsync("Fay", "Visitee");
        return new Scene(church, team, rule, person, ada, ben, cara, outsider,
            await AddLoginAsync(church, "ada@example.org", personId: ada),
            await AddLoginAsync(church, "ben@example.org", personId: ben),
            await AddLoginAsync(church, "viewer@example.org"),
            await AddLoginAsync(church, "dev@example.org", personId: dev));
    }

    private static Task MakeAsync(IServiceProvider scope, Scene s, int caregiver, CareRowTarget? target = null) =>
        scope.GetRequiredService<IMakeAssignmentService>().MakeAsync(s.Team, target ?? s.Target, caregiver);

    private static Task<CommitteeCareList> ListAsync(IServiceProvider scope, Scene s) => scope.GetRequiredService<IGetCareListService>().GetAsync(s.Team);

    [Fact]
    public async Task Assigning_shows_on_the_next_read_and_raises_that_Caregivers_count_reassigning_moves_it_and_removing_clears_it()
    {
        var s = await SceneAsync();
        var coordinator = Call(s.Church, s.AdaLogin);

        await MakeAsync(coordinator, s, s.Ben);
        var assigned = await ListAsync(coordinator, s);
        Assert.Equal(s.Ben, assigned.Rows.Single(r => r.Key == $"rule:{s.Rule}:person:{s.Person}").GoingCaregiverId);
        Assert.Equal([0, 1, 0], assigned.Caregivers.Select(c => c.Held).ToArray());

        await MakeAsync(coordinator, s, s.Cara);
        var moved = await ListAsync(coordinator, s);
        Assert.Equal([0, 0, 1], moved.Caregivers.Select(c => c.Held).ToArray());
        Assert.Equal(s.Cara, moved.Rows.Single(r => r.Subject.Name == "Fay Visitee").GoingCaregiverId);

        await coordinator.GetRequiredService<IRemoveAssignmentService>().RemoveAsync(s.Team, s.Target);
        var cleared = await ListAsync(coordinator, s);
        Assert.Equal([0, 0, 0], cleared.Caregivers.Select(c => c.Held).ToArray());
        Assert.Null(cleared.Rows.Single(r => r.Subject.Name == "Fay Visitee").GoingCaregiverId);
    }

    [Fact]
    public async Task A_Need_can_be_assigned_and_the_Assignment_ends_when_a_completed_Connection_is_logged_from_it()
    {
        var s = await SceneAsync();
        var need = await AddNeedAsync(s.Church, s.Person, s.Team, "Home from hospital");
        var target = new CareRowTarget(null, null, null, need);
        var coordinator = Call(s.Church, s.AdaLogin);

        await MakeAsync(coordinator, s, s.Ben, target);
        Assert.Equal(s.Ben, (await ListAsync(coordinator, s)).Rows.Single(r => r.Need?.Id == need).GoingCaregiverId);

        await AddConnectionAsync(s.Church, s.Ben, s.Team, Today, Abstractions.LogConnection.Outcome.Completed, [s.Person], need);
        var after = await ListAsync(coordinator, s);

        Assert.DoesNotContain(after.Rows, r => r.Need?.Id == need);
        Assert.Equal(0, after.Caregivers.Single(c => c.PersonId == s.Ben).Held);
    }

    [Fact]
    public async Task Assigning_a_Caregiver_not_on_the_Team_a_row_that_is_not_due_or_a_Standing_Team_is_refused()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);
        var standing = await s.Church.AddTeamAsync("Test Standing", TeamType.Standing, s.Ben);
        var current = await s.Church.AddPersonAsync("Gus", "Currentmoor");
        await s.Church.AddConnectionAsync(s.Ben, s.Team, Today.AddDays(-2), current);

        await Assert.ThrowsAsync<ArgumentException>(() => MakeAsync(admin, s, s.Outsider));
        await Assert.ThrowsAsync<ArgumentException>(() => MakeAsync(admin, s, s.Ben, new CareRowTarget(s.Rule, current, null, null)));
        await Assert.ThrowsAsync<ArgumentException>(() => MakeAsync(admin, s, s.Ben, new CareRowTarget(s.Rule, null, null, null)));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            admin.GetRequiredService<IMakeAssignmentService>().MakeAsync(standing, s.Target, s.Ben));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            admin.GetRequiredService<IRemoveAssignmentService>().RemoveAsync(standing, s.Target));
    }

    [Fact]
    public async Task This_Teams_Coordinator_and_an_Admin_succeed_and_everyone_else_is_refused_in_Domain()
    {
        var s = await SceneAsync();

        await MakeAsync(Call(s.Church, s.AdaLogin), s, s.Ben);       // Coordinator, whose Role is Viewer
        await MakeAsync(CallAsAdmin(s.Church), s, s.Cara);           // Admin

        await Assert.ThrowsAsync<NotPermittedException>(() => MakeAsync(Call(s.Church, s.BenLogin), s, s.Ben));           // a Caregiver on the Team
        await Assert.ThrowsAsync<NotPermittedException>(() => MakeAsync(Call(s.Church, s.OtherCoordinatorLogin), s, s.Ben)); // another Team's Coordinator
        await Assert.ThrowsAsync<NotPermittedException>(() => MakeAsync(Call(s.Church, s.ViewerLogin), s, s.Ben));         // a Viewer
        await Assert.ThrowsAsync<NotPermittedException>(() =>
            Call(s.Church, s.BenLogin).GetRequiredService<IRemoveAssignmentService>().RemoveAsync(s.Team, s.Target));
        await Assert.ThrowsAsync<NotPermittedException>(() =>
            Call(s.Church, s.OtherCoordinatorLogin).GetRequiredService<IRemoveAssignmentService>().RemoveAsync(s.Team, s.Target));
    }

    [Fact]
    public async Task Each_change_is_written_to_the_audit_table_and_a_replaced_Assignment_is_ended_not_erased()
    {
        var s = await SceneAsync();
        var coordinator = Call(s.Church, s.AdaLogin);

        await MakeAsync(coordinator, s, s.Ben);
        await MakeAsync(coordinator, s, s.Cara);
        await coordinator.GetRequiredService<IRemoveAssignmentService>().RemoveAsync(s.Team, s.Target);

        await using var context = s.Church.Context();
        var assignments = await context.Assignments.IncludingDeleted().ToListAsync();
        Assert.Equal(2, assignments.Count);
        Assert.All(assignments, a => Assert.True(a.IsDeleted));
        var entries = await context.AuditEntries.Where(e => e.RecordType == "Assignment").ToListAsync();
        Assert.Equal(2, entries.Count(e => e.Action == AuditAction.Added));
        Assert.Equal(2, entries.Count(e => e.Action == AuditAction.Removed));
        Assert.All(entries, e => Assert.Equal(s.AdaLogin, e.LoginId));
    }
}
