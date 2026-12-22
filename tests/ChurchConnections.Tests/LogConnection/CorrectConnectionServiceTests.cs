using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.LogConnection;

/// <summary>Changing and removing a Connection through <see cref="IChangeConnectionService"/> and <see cref="IRemoveConnectionService"/>.</summary>
public class CorrectConnectionServiceTests : LogConnectionTest
{
    private const string ElderRule = "Yearly Elder visit";

    private Task<SavedConnection> LogAs(LogScene scene, int loginId, LogConnectionRequest request) =>
        As(scene.Church, loginId).GetRequiredService<ILogConnectionService>().LogAsync(request);

    private Task<SavedConnection> ChangeAs(LogScene scene, int loginId, ChangeConnectionRequest request) =>
        As(scene.Church, loginId).GetRequiredService<IChangeConnectionService>().ChangeAsync(request);

    private Task<RemovedConnection> RemoveAs(LogScene scene, int loginId, int connectionId) =>
        As(scene.Church, loginId).GetRequiredService<IRemoveConnectionService>().RemoveAsync(connectionId);

    /// <summary>Logs a completed Elder visit to the Pellworths by a Caregiver, made for the Elders from the Elder Rule.</summary>
    private async Task<(int Id, ChangeConnectionRequest Same)> LoggedElderVisitAsync(LogScene scene, int caregiver, DateOnly? date = null)
    {
        var kind = await scene.Church.KindIdAsync("Visit");
        var reason = await scene.Church.ReasonIdAsync("Elder visit");
        var saved = await LogAs(scene, scene.AdminLogin, new LogConnectionRequest(
            [scene.Dorothy, scene.Clement], caregiver, date ?? Today, kind, reason, Outcome.Completed, null, null, null,
            await scene.Church.RuleIdAsync(ElderRule), null, null));
        return (saved.ConnectionId, new ChangeConnectionRequest(
            saved.ConnectionId, [scene.Dorothy, scene.Clement], caregiver, date ?? Today, kind, reason, Outcome.Completed, null, null, null, null));
    }

    private async Task<(int Id, ChangeConnectionRequest Same)> LoggedNeedVisitAsync(LogScene scene, int needId, Outcome outcome)
    {
        var kind = await scene.Church.KindIdAsync("Visit");
        var reason = await scene.Church.ReasonIdAsync("Need");
        var saved = await LogAs(scene, scene.PimLogin, new LogConnectionRequest(
            [scene.Mabel], scene.Pim, Today, kind, reason, outcome, null, null, null, null, needId, null));
        return (saved.ConnectionId, new ChangeConnectionRequest(saved.ConnectionId, [scene.Mabel], scene.Pim, Today, kind, reason, outcome, null, null, null, null));
    }

    private async Task<int> NewNeedAsync(LogScene scene) => await AddNeedAsync(scene.Church, scene.Mabel, scene.Committee, "Need", Today.AddDays(-3));

    [Fact]
    public async Task Changing_the_Outcome_from_Completed_to_Attempted_returns_the_Household_to_the_state_it_had_without_it()
    {
        var scene = await SceneAsync();
        await SetRuleTookEffectAsync(scene.Church, ElderRule, new DateOnly(2025, 10, 1));
        var (id, same) = await LoggedElderVisitAsync(scene, scene.Olga);
        var household = CareSubject.OfHousehold(scene.PellworthHousehold);
        Assert.Equal(CareState.Current, await StateAsync(scene.Church, ElderRule, household));

        await ChangeAs(scene, scene.OlgaLogin, same with { Outcome = Outcome.Attempted });

        Assert.Equal(CareState.Overdue, await StateAsync(scene.Church, ElderRule, household));
        Assert.Equal(id, Assert.Single((await LoadCareAsync(scene.Church)).Snapshot.Connections).Id);
    }

    [Fact]
    public async Task Changing_the_date_moves_the_due_date()
    {
        var scene = await SceneAsync();
        await SetRuleTookEffectAsync(scene.Church, ElderRule, new DateOnly(2025, 10, 1));
        var (_, same) = await LoggedElderVisitAsync(scene, scene.Olga, Today.AddDays(-10));
        var ruleId = await scene.Church.RuleIdAsync(ElderRule);
        DateOnly DueOf(LoadedCare care) => RuleStates.GetStates(care.Snapshot, care.FineTuning, Today)
            .Single(s => s.RuleId == ruleId && s.Subject == CareSubject.OfHousehold(scene.PellworthHousehold)).Due;
        Assert.Equal(Today.AddDays(-10).AddDays(365), DueOf(await LoadCareAsync(scene.Church)));

        await ChangeAs(scene, scene.OlgaLogin, same with { Date = Today });

        Assert.Equal(Today.AddDays(365), DueOf(await LoadCareAsync(scene.Church)));
    }

    [Fact]
    public async Task Changing_a_Connection_to_a_future_date_or_two_Households_is_refused()
    {
        var scene = await SceneAsync();
        var (_, same) = await LoggedElderVisitAsync(scene, scene.Olga);

        await Assert.ThrowsAsync<InvalidConnectionException>(() => ChangeAs(scene, scene.OlgaLogin, same with { Date = Today.AddDays(1) }));
        await Assert.ThrowsAsync<InvalidConnectionException>(() => ChangeAs(scene, scene.OlgaLogin, same with { VisiteeIds = [scene.Dorothy, scene.Mabel] }));
    }

    [Fact]
    public async Task Changing_the_Visitees_replaces_who_is_on_the_Connection()
    {
        var scene = await SceneAsync();
        var (id, same) = await LoggedElderVisitAsync(scene, scene.Olga);

        await ChangeAs(scene, scene.OlgaLogin, same with { VisiteeIds = [scene.Clement] });

        var connection = Assert.Single((await LoadCareAsync(scene.Church)).Snapshot.Connections, c => c.Id == id);
        Assert.Equal([scene.Clement], connection.VisiteeIds);
    }

    [Fact]
    public async Task Removing_a_Connection_takes_it_off_every_Timeline_and_stops_it_counting_and_the_row_still_exists_as_deleted()
    {
        var scene = await SceneAsync();
        await SetRuleTookEffectAsync(scene.Church, ElderRule, new DateOnly(2025, 10, 1));
        var (id, _) = await LoggedElderVisitAsync(scene, scene.Olga);

        await RemoveAs(scene, scene.OlgaLogin, id);

        Assert.Empty((await LoadCareAsync(scene.Church)).Snapshot.Connections);
        Assert.Equal(CareState.Overdue, await StateAsync(scene.Church, ElderRule, CareSubject.OfHousehold(scene.PellworthHousehold)));
        await using var context = scene.Church.Context();
        Assert.True((await context.Connections.IgnoreQueryFilters().SingleAsync(c => c.Id == id)).IsDeleted);
    }

    [Theory]
    [InlineData(Outcome.Attempted)]
    [InlineData(Outcome.Declined)]
    public async Task Changing_the_completed_Connection_that_closed_a_Need_to_attempted_or_declined_reopens_it(Outcome outcome)
    {
        var scene = await SceneAsync();
        var needId = await NewNeedAsync(scene);
        var (_, same) = await LoggedNeedVisitAsync(scene, needId, Outcome.Completed);
        Assert.DoesNotContain(needId, await OpenNeedIdsAsync(scene.Church));

        var saved = await ChangeAs(scene, scene.PimLogin, same with { Outcome = outcome });

        Assert.Equal(needId, saved.ReopenedNeedId);
        Assert.Contains(needId, await OpenNeedIdsAsync(scene.Church));
        var care = await LoadCareAsync(scene.Church);
        Assert.Contains(TeamCare.Build(care.Snapshot, care.FineTuning, Today, scene.Committee).Rows, row => row.NeedId == needId);
    }

    [Fact]
    public async Task Removing_the_completed_Connection_that_closed_a_Need_reopens_it()
    {
        var scene = await SceneAsync();
        var needId = await NewNeedAsync(scene);
        var (id, _) = await LoggedNeedVisitAsync(scene, needId, Outcome.Completed);

        var removed = await RemoveAs(scene, scene.PimLogin, id);

        Assert.Equal(needId, removed.ReopenedNeedId);
        Assert.Contains(needId, await OpenNeedIdsAsync(scene.Church));
    }

    [Fact]
    public async Task Changing_an_attempted_Connection_logged_from_a_Need_to_completed_closes_it()
    {
        var scene = await SceneAsync();
        var needId = await NewNeedAsync(scene);
        var (_, same) = await LoggedNeedVisitAsync(scene, needId, Outcome.Attempted);
        Assert.Contains(needId, await OpenNeedIdsAsync(scene.Church));

        var saved = await ChangeAs(scene, scene.PimLogin, same with { Outcome = Outcome.Completed });

        Assert.Equal(needId, saved.ClosedNeedId);
        Assert.DoesNotContain(needId, await OpenNeedIdsAsync(scene.Church));
    }

    [Fact]
    public async Task A_Need_closed_by_hand_stays_closed_when_a_Connection_with_that_Person_is_changed_or_removed()
    {
        var scene = await SceneAsync();
        var needId = await NewNeedAsync(scene);
        await CloseNeedByHandAsync(scene.Church, needId, Today);
        var (id, same) = await LoggedNeedVisitAsync(scene, needId, Outcome.Completed);

        var changed = await ChangeAs(scene, scene.PimLogin, same with { Outcome = Outcome.Attempted });
        var removed = await RemoveAs(scene, scene.PimLogin, id);

        Assert.Null(changed.ReopenedNeedId);
        Assert.Null(removed.ReopenedNeedId);
        Assert.DoesNotContain(needId, await OpenNeedIdsAsync(scene.Church));
    }

    [Fact]
    public async Task A_Connection_logged_from_a_Rule_or_Need_keeps_its_Team_when_changed_and_one_logged_from_neither_may_move_Team()
    {
        var scene = await SceneAsync();
        var (_, fromRule) = await LoggedElderVisitAsync(scene, scene.Quin);
        var free = await LogAs(scene, scene.QuinLogin, new LogConnectionRequest(
            [scene.Mabel], scene.Quin, Today, fromRule.KindId, fromRule.ReasonId, Outcome.Completed, null, null, null, null, null, scene.Elders));

        var keptRuleTeam = await ChangeAs(scene, scene.QuinLogin, fromRule with { TeamId = scene.Committee });
        var moved = await ChangeAs(scene, scene.QuinLogin, new ChangeConnectionRequest(
            free.ConnectionId, [scene.Mabel], scene.Quin, Today, fromRule.KindId, fromRule.ReasonId, Outcome.Completed, null, null, null, scene.Committee));

        Assert.Equal(scene.Elders, keptRuleTeam.TeamId);
        Assert.Equal(scene.Committee, moved.TeamId);
        await Assert.ThrowsAsync<InvalidConnectionException>(() => ChangeAs(scene, scene.QuinLogin, new ChangeConnectionRequest(
            free.ConnectionId, [scene.Mabel], scene.Quin, Today, fromRule.KindId, fromRule.ReasonId, Outcome.Completed, null, null, null, scene.Pastor)));
    }

    [Fact]
    public async Task A_caller_who_may_not_see_Mood_keeps_the_Mood_when_they_change_the_Connection_and_send_none()
    {
        var scene = await SceneAsync();
        var (id, same) = await LoggedElderVisitAsync(scene, scene.Quin);
        await ChangeAs(scene, scene.AdminLogin, same with { ArrivalFace = 2, DepartureFace = 5 });

        await ChangeAs(scene, scene.QuinLogin, same with { Date = Today.AddDays(-1) });

        await using var context = scene.Church.Context();
        var stored = await context.Connections.SingleAsync(c => c.Id == id);
        Assert.Equal((2, 5), (stored.ArrivalFace, stored.DepartureFace));
    }

    [Fact]
    public async Task A_caller_who_may_not_see_the_Note_keeps_the_Note_when_they_change_the_Connection_and_send_none()
    {
        var scene = await SceneAsync();
        await using (var context = scene.Church.Context())
        {
            (await context.Churches.SingleAsync(c => c.Id == scene.Church.Id)).NotesEnabled = true;
            await context.SaveChangesAsync();
        }

        var (id, same) = await LoggedElderVisitAsync(scene, scene.Quin);
        await ChangeAs(scene, scene.AdminLogin, same with { Note = "Asked about the grandchildren" });

        // Quin is a Viewer, whom the Note field is closed to: the form handed him a blank Note.
        await ChangeAs(scene, scene.QuinLogin, same with { Date = Today.AddDays(-1) });

        await using var read = scene.Church.Context();
        Assert.Equal("Asked about the grandchildren", (await read.Connections.SingleAsync(c => c.Id == id)).Note);
    }

    [Fact]
    public async Task Changing_only_the_date_leaves_a_Caregivers_own_Mood_first_hand_even_when_an_Admin_makes_the_change()
    {
        var scene = await SceneAsync();
        var kind = await scene.Church.KindIdAsync("Visit");
        var reason = await scene.Church.ReasonIdAsync("Elder visit");
        var saved = await LogAs(scene, scene.QuinLogin, new LogConnectionRequest(
            [scene.Dorothy, scene.Clement], scene.Quin, Today, kind, reason, Outcome.Completed, 2, 4, null,
            await scene.Church.RuleIdAsync(ElderRule), null, null));

        await ChangeAs(scene, scene.AdminLogin, new ChangeConnectionRequest(
            saved.ConnectionId, [scene.Dorothy, scene.Clement], scene.Quin, Today.AddDays(-1), kind, reason, Outcome.Completed, 2, 4, null, null));

        await using var context = scene.Church.Context();
        var stored = await context.Connections.SingleAsync(c => c.Id == saved.ConnectionId);
        Assert.True(stored.MoodEnteredByCaregiver);
        Assert.Equal((2, 4), (stored.ArrivalFace, stored.DepartureFace));

        // Changing a face by an Admin does make it secondhand.
        await ChangeAs(scene, scene.AdminLogin, new ChangeConnectionRequest(
            saved.ConnectionId, [scene.Dorothy, scene.Clement], scene.Quin, Today.AddDays(-1), kind, reason, Outcome.Completed, 3, 4, null, null));
        await using var after = scene.Church.Context();
        Assert.False((await after.Connections.SingleAsync(c => c.Id == saved.ConnectionId)).MoodEnteredByCaregiver);
    }

    [Fact]
    public async Task Each_is_accepted_from_the_Connections_own_Caregiver_the_Coordinator_of_its_Team_and_an_Admin()
    {
        var scene = await SceneAsync();
        foreach (var login in new[] { scene.QuinLogin, scene.OlgaLogin, scene.AdminLogin })
        {
            var (id, same) = await LoggedElderVisitAsync(scene, scene.Quin);

            await ChangeAs(scene, login, same with { Date = Today.AddDays(-1) });
            await RemoveAs(scene, login, id);
        }
    }

    [Fact]
    public async Task Each_is_refused_from_a_Coordinator_of_another_Team_the_Caregiver_is_also_on_because_the_recorded_Team_decides()
    {
        var scene = await SceneAsync();
        var (id, same) = await LoggedElderVisitAsync(scene, scene.Quin);

        await Assert.ThrowsAsync<NotPermittedException>(() => ChangeAs(scene, scene.PimLogin, same));
        await Assert.ThrowsAsync<NotPermittedException>(() => RemoveAs(scene, scene.PimLogin, id));
    }

    [Fact]
    public async Task Each_is_refused_from_others_who_are_not_the_Caregiver_nor_the_Teams_Coordinator()
    {
        var scene = await SceneAsync();
        var (id, same) = await LoggedElderVisitAsync(scene, scene.Olga);

        foreach (var login in new[] { scene.RueLogin, scene.QuinLogin, scene.SamLogin })
        {
            await Assert.ThrowsAsync<NotPermittedException>(() => ChangeAs(scene, login, same));
            await Assert.ThrowsAsync<NotPermittedException>(() => RemoveAs(scene, login, id));
        }
    }

    [Fact]
    public async Task Each_writes_an_audit_row_with_who_did_it()
    {
        var scene = await SceneAsync();
        var (id, same) = await LoggedElderVisitAsync(scene, scene.Quin);

        await ChangeAs(scene, scene.OlgaLogin, same with { Date = Today.AddDays(-2) });
        await RemoveAs(scene, scene.QuinLogin, id);

        await using var context = scene.Church.Context();
        var entries = await context.AuditEntries.Where(e => e.RecordType == "Connection" && e.RecordId == id).OrderBy(e => e.Id).ToListAsync();
        Assert.Equal([AuditAction.Added, AuditAction.Changed, AuditAction.Removed], entries.Select(e => e.Action));
        Assert.Equal([scene.AdminLogin, scene.OlgaLogin, scene.QuinLogin], entries.Select(e => e.LoginId));
    }

    [Fact]
    public async Task Changing_or_removing_a_Connection_that_does_not_exist_is_refused()
    {
        var scene = await SceneAsync();
        var (_, same) = await LoggedElderVisitAsync(scene, scene.Olga);

        await Assert.ThrowsAsync<InvalidConnectionException>(() => ChangeAs(scene, scene.AdminLogin, same with { ConnectionId = 9999 }));
        await Assert.ThrowsAsync<InvalidConnectionException>(() => RemoveAs(scene, scene.AdminLogin, 9999));
    }
}
