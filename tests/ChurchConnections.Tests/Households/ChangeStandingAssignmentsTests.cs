using ChurchConnections.Abstractions.Households;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Households;

/// <summary>Changing who holds Households: all or nothing, undoable, and leaving each Household's history alone.</summary>
public class ChangeStandingAssignmentsTests : HouseholdsTest
{
    private async Task<(Scene Scene, int[] Households)> StartAsync(int households = 3)
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        return (scene, await AddHouseholdsAsync(scene.Church, households));
    }

    private async Task<int?[]> HoldersAsync(Scene scene, int[] households) =>
        (await ReadAsCoordinatorAsync(scene)).Households.OrderBy(h => h.HouseholdId).Select(h => h.CaregiverId).ToArray();

    [Fact]
    public async Task Giving_a_Household_a_Caregiver_is_read_back_and_the_Household_stops_waiting()
    {
        var (scene, households) = await StartAsync(1);

        var result = await ChangeAsync(scene, new StandingChange(households[0], null, scene.Ben));

        Assert.Equal(StandingChangeOutcome.Applied, result.Outcome);
        var page = await ReadAsCoordinatorAsync(scene);
        Assert.Equal(scene.Ben, page.Households.Single().CaregiverId);
        Assert.Equal(0, page.NoCaregiverCount);
        Assert.Equal(1, page.Caregivers.Single(c => c.CaregiverId == scene.Ben).HouseholdCount);
    }

    [Fact]
    public async Task A_Household_held_by_a_Caregiver_since_removed_from_the_Team_reads_as_having_none_and_can_be_given_to_someone()
    {
        var (scene, households) = await StartAsync(1);
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, households[0]);
        await using (var context = scene.Church.Context())
        {
            (await context.TeamCaregivers.SingleAsync(c => c.TeamId == scene.Team && c.PersonId == scene.Cara)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var page = await ReadAsCoordinatorAsync(scene);
        var result = await ChangeAsync(scene, new StandingChange(households[0], null, scene.Ben));
        var visits = await GetAsAdminAsync(scene);

        Assert.Null(page.Households.Single().CaregiverId);
        Assert.Equal(1, page.NoCaregiverCount);
        Assert.Equal(StandingChangeOutcome.Applied, result.Outcome);
        Assert.Equal([scene.Ben], (await ReadAsCoordinatorAsync(scene)).Households.Select(h => h.CaregiverId!.Value).ToArray());
        Assert.Null(visits.NoCaregiver);
    }

    [Fact]
    public async Task Moving_a_Household_ends_the_old_Standing_assignment_and_starts_a_new_one()
    {
        var (scene, households) = await StartAsync(1);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);

        await ChangeAsync(scene, new StandingChange(households[0], scene.Ada, scene.Cara));

        await using var context = scene.Church.Context();
        var rows = await context.StandingAssignments.IncludingDeleted().Where(s => s.HouseholdId == households[0]).OrderBy(s => s.Id).ToListAsync();
        Assert.Equal([(scene.Ada, true), (scene.Cara, false)], rows.Select(r => (r.CaregiverId, r.IsDeleted)).ToArray());
        Assert.Equal(Today, rows[1].BeganOn);
    }

    [Fact]
    public async Task A_batch_changes_every_Household_in_it()
    {
        var (scene, households) = await StartAsync(4);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[1]);

        var result = await ChangeAsync(
            scene,
            new StandingChange(households[0], scene.Ada, scene.Ben),
            new StandingChange(households[1], scene.Ada, scene.Cara),
            new StandingChange(households[2], null, scene.Ben));

        Assert.Equal(StandingChangeOutcome.Applied, result.Outcome);
        Assert.Equal([scene.Ben, scene.Cara, scene.Ben, null], await HoldersAsync(scene, households));
    }

    [Fact]
    public async Task Passing_the_returned_previous_Caregivers_back_restores_every_Household_including_ones_that_had_none()
    {
        var (scene, households) = await StartAsync(3);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, households[1]);
        var before = await HoldersAsync(scene, households);

        var changed = await ChangeAsync(
            scene,
            new StandingChange(households[0], scene.Ada, scene.Ben),
            new StandingChange(households[1], scene.Cara, null),
            new StandingChange(households[2], null, scene.Cara));
        Assert.NotEqual(before, await HoldersAsync(scene, households));

        var undone = await ChangeAsync(scene, changed.Previous.ToArray());

        Assert.Equal(StandingChangeOutcome.Applied, undone.Outcome);
        Assert.Equal(before, await HoldersAsync(scene, households));
        Assert.Equal([scene.Ada, scene.Cara, null], before);
    }

    [Fact]
    public async Task A_Household_someone_else_has_changed_refuses_the_whole_batch_and_changes_nothing()
    {
        var (scene, households) = await StartAsync(3);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[1]);
        await MoveHouseholdAsync(scene.Church, scene.Team, households[1], scene.Cara);

        var result = await ChangeAsync(
            scene,
            new StandingChange(households[0], scene.Ada, scene.Ben),
            new StandingChange(households[1], scene.Ada, scene.Ben),
            new StandingChange(households[2], null, scene.Ben));

        Assert.Equal(StandingChangeOutcome.NotAsExpected, result.Outcome);
        Assert.Equal([households[1]], result.HouseholdIdsNotAsExpected.ToArray());
        Assert.Empty(result.Previous);
        Assert.Equal([scene.Ada, scene.Cara, null], await HoldersAsync(scene, households));
    }

    [Fact]
    public async Task Expecting_no_Caregiver_for_a_Household_that_now_has_one_is_not_as_expected()
    {
        var (scene, households) = await StartAsync(1);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);

        var result = await ChangeAsync(scene, new StandingChange(households[0], null, scene.Ben));

        Assert.Equal(StandingChangeOutcome.NotAsExpected, result.Outcome);
        Assert.Equal(scene.Ada, await HolderAsync(scene.Church, scene.Team, households[0]));
    }

    [Fact]
    public async Task A_Household_the_Teams_Rules_do_not_cover_or_a_Caregiver_not_on_the_Team_refuses_the_whole_batch()
    {
        var (scene, households) = await StartAsync(2);
        var (uncovered, _) = await AddHouseholdAsync(scene.Church, "Away", "Jo");
        await using (var context = scene.Church.Context())
        {
            var moved = await scene.Church.MembershipStatusIdAsync("Moved away");
            foreach (var person in context.Persons.Where(p => p.HouseholdId == uncovered))
            {
                person.MembershipStatusId = moved;
            }

            await context.SaveChangesAsync();
        }

        var notCovered = await ChangeAsync(scene, new StandingChange(households[0], null, scene.Ben), new StandingChange(uncovered, null, scene.Ben));
        var stranger = await scene.Church.AddPersonAsync("Sol", "Nowhere", status: "Inactive");
        var notOnTeam = await ChangeAsync(scene, new StandingChange(households[0], null, scene.Ben), new StandingChange(households[1], null, stranger));

        Assert.Equal(StandingChangeOutcome.NotOnTeam, notCovered.Outcome);
        Assert.Equal(StandingChangeOutcome.NotOnTeam, notOnTeam.Outcome);
        Assert.Equal([null, null], await HoldersAsync(scene, households));
    }

    [Fact]
    public async Task Another_churchs_Household_cannot_be_changed()
    {
        var (scene, _) = await StartAsync(1);
        var other = await NewChurchAsync();
        var theirs = (await AddHouseholdAsync(other, "Theirs", "Kit")).Household;

        var result = await ChangeAsync(scene, new StandingChange(theirs, null, scene.Ben));

        Assert.Equal(StandingChangeOutcome.NotOnTeam, result.Outcome);
        Assert.Null(await HolderAsync(other, scene.Team, theirs));
    }

    [Fact]
    public async Task A_change_that_changes_nothing_is_skipped_and_has_nothing_to_undo()
    {
        var (scene, households) = await StartAsync(2);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);

        var result = await ChangeAsync(scene, new StandingChange(households[0], scene.Ada, scene.Ada), new StandingChange(households[1], null, null));

        Assert.Equal(StandingChangeOutcome.Applied, result.Outcome);
        Assert.Empty(result.Previous);
        await using var context = scene.Church.Context();
        Assert.Equal(1, await context.StandingAssignments.IncludingDeleted().CountAsync(s => s.TeamId == scene.Team));
    }

    [Fact]
    public async Task Naming_one_Household_twice_is_refused()
    {
        var (scene, households) = await StartAsync(1);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            ChangeAsync(scene, new StandingChange(households[0], null, scene.Ben), new StandingChange(households[0], null, scene.Cara)));
    }

    [Fact]
    public async Task Every_changed_Standing_assignment_is_in_the_audit_table_with_who_made_it()
    {
        var (scene, households) = await StartAsync(1);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, households[0]);

        await ChangeAsync(scene, new StandingChange(households[0], scene.Ada, scene.Ben));

        await using var context = scene.Church.Context();
        var rows = await context.StandingAssignments.IncludingDeleted().Where(s => s.HouseholdId == households[0]).OrderBy(s => s.Id).ToListAsync();
        var entries = await context.AuditEntries.Where(e => e.RecordType == "StandingAssignment").OrderBy(e => e.Id).ToListAsync();
        Assert.Contains(entries, e => e.RecordId == rows[0].Id && e.Action == AuditAction.Removed);
        var added = Assert.Single(entries, e => e.RecordId == rows[1].Id);
        Assert.Equal(AuditAction.Added, added.Action);
        Assert.Equal(scene.AdaLogin, added.LoginId);
    }

    [Fact]
    public async Task A_moved_Household_keeps_its_visit_history_state_and_due_date()
    {
        var (scene, _) = await StartAsync(1);
        var (quills, quillPeople) = await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, quills);
        await AddConnectionAsync(scene.Church, scene.Ada, scene.Team, Today.AddDays(-400), Abstractions.LogConnection.Outcome.Completed, quillPeople);
        var visits = Visits(scene.Church, scene.Church.AdminLoginId).GetRequiredService<Abstractions.MyVisits.IGetMyVisitsService>();
        var before = (await visits.GetAsync(scene.Team)).Others.Single(o => o.CaregiverId == scene.Ada).Rows.Single();

        await ChangeAsync(scene, new StandingChange(quills, scene.Ada, scene.Cara));

        var after = (await visits.GetAsync(scene.Team)).Others.Single(o => o.CaregiverId == scene.Cara).Rows.Single();
        Assert.Equal(Abstractions.CareList.CareState.Overdue, before.State);
        Assert.Equal((before.State, before.Due, before.Lateness, before.LastVisit!.Date), (after.State, after.Due, after.Lateness, after.LastVisit!.Date));
    }

    [Fact]
    public async Task Changing_a_Committee_Team_is_refused_as_not_Standing()
    {
        var scene = await SceneAsync();
        var committee = await scene.Church.AddTeamAsync("Committee", TeamType.Committee, scene.Ada);

        await Assert.ThrowsAsync<NotAStandingTeamException>(() =>
            Households(scene.Church, scene.AdaLogin).GetRequiredService<IChangeStandingAssignmentsService>().ChangeAsync(committee, []));
    }
}
