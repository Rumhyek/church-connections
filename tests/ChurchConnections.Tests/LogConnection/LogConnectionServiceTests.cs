using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.LogConnection;

/// <summary>Saving a Connection through <see cref="ILogConnectionService"/> as a given signed-in user, against a real PostgreSQL.</summary>
public class LogConnectionServiceTests : LogConnectionTest
{
    private const string ElderRule = "Yearly Elder visit";
    private const string HomeBoundRule = "Monthly home bound visit";

    private ILogConnectionService Log(LogScene scene, int loginId) => As(scene.Church, loginId).GetRequiredService<ILogConnectionService>();

    private async Task<LogConnectionRequest> ElderVisitAsync(
        LogScene scene, Outcome outcome = Outcome.Completed, int? caregiver = null, int[]? visitees = null, string kind = "Visit", string reason = "Elder visit") =>
        new(
            visitees ?? [scene.Dorothy, scene.Clement],
            caregiver ?? scene.Olga,
            Today,
            await scene.Church.KindIdAsync(kind),
            await scene.Church.ReasonIdAsync(reason),
            outcome,
            null, null, null,
            await scene.Church.RuleIdAsync(ElderRule),
            null, null);

    private async Task MakeEldersOverdueAsync(LogScene scene) =>
        await SetRuleTookEffectAsync(scene.Church, ElderRule, new DateOnly(2025, 10, 1));

    [Fact]
    public async Task A_completed_Connection_makes_the_Household_Current_under_a_Rule_that_accepts_it_and_names_the_Team_now_showing_it_done()
    {
        var scene = await SceneAsync();
        await MakeEldersOverdueAsync(scene);
        var household = CareSubject.OfHousehold(scene.PellworthHousehold);
        Assert.Equal(CareState.Overdue, await StateAsync(scene.Church, ElderRule, household));

        var saved = await Log(scene, scene.OlgaLogin).LogAsync(await ElderVisitAsync(scene));

        Assert.Equal(CareState.Current, await StateAsync(scene.Church, ElderRule, household));
        Assert.Equal(scene.Elders, saved.TeamId);
        Assert.Equal("Elders", saved.TeamName);
        Assert.Equal([scene.Elders], saved.TeamsNowShowingDone.Select(t => t.TeamId));
        Assert.Null(saved.ClosedNeedId);
    }

    [Fact]
    public async Task A_completed_Connection_of_a_Kind_the_Rule_does_not_accept_leaves_the_Rule_unchanged()
    {
        var scene = await SceneAsync();
        await MakeEldersOverdueAsync(scene);

        var saved = await Log(scene, scene.OlgaLogin).LogAsync(await ElderVisitAsync(scene, kind: "Call"));

        Assert.Equal(CareState.Overdue, await StateAsync(scene.Church, ElderRule, CareSubject.OfHousehold(scene.PellworthHousehold)));
        Assert.Empty(saved.TeamsNowShowingDone);
    }

    [Theory]
    [InlineData(Outcome.Attempted)]
    [InlineData(Outcome.Declined)]
    public async Task An_attempted_or_declined_Connection_appears_on_the_Timeline_and_changes_no_state(Outcome outcome)
    {
        var scene = await SceneAsync();
        await MakeEldersOverdueAsync(scene);

        var saved = await Log(scene, scene.OlgaLogin).LogAsync(await ElderVisitAsync(scene, outcome));

        Assert.Equal(CareState.Overdue, await StateAsync(scene.Church, ElderRule, CareSubject.OfHousehold(scene.PellworthHousehold)));
        var connection = Assert.Single((await LoadCareAsync(scene.Church)).Snapshot.Connections, c => c.Id == saved.ConnectionId);
        Assert.Equal(outcome, connection.Outcome);
        Assert.Empty(saved.TeamsNowShowingDone);
    }

    [Fact]
    public async Task Several_Visitees_of_one_Household_make_one_Connection_that_is_on_each_Visitees_Timeline()
    {
        var scene = await SceneAsync();

        var saved = await Log(scene, scene.OlgaLogin).LogAsync(await ElderVisitAsync(scene));

        var connections = (await LoadCareAsync(scene.Church)).Snapshot.Connections.Where(c => c.Id == saved.ConnectionId).ToList();
        var only = Assert.Single(connections);
        Assert.Equal([scene.Dorothy, scene.Clement], only.VisiteeIds.Order());
    }

    [Fact]
    public async Task Visitees_from_two_Households_are_refused()
    {
        var scene = await SceneAsync();
        var request = await ElderVisitAsync(scene, visitees: [scene.Dorothy, scene.Mabel]);

        await Assert.ThrowsAsync<InvalidConnectionException>(() => Log(scene, scene.OlgaLogin).LogAsync(request));
    }

    [Fact]
    public async Task No_Visitee_is_refused()
    {
        var scene = await SceneAsync();
        var request = await ElderVisitAsync(scene, visitees: []);

        await Assert.ThrowsAsync<InvalidConnectionException>(() => Log(scene, scene.OlgaLogin).LogAsync(request));
    }

    [Fact]
    public async Task A_date_in_the_future_is_refused_and_today_is_accepted()
    {
        var scene = await SceneAsync();
        var request = await ElderVisitAsync(scene);

        await Assert.ThrowsAsync<InvalidConnectionException>(() => Log(scene, scene.OlgaLogin).LogAsync(request with { Date = Today.AddDays(1) }));
        await Log(scene, scene.OlgaLogin).LogAsync(request with { Date = Today });
    }

    [Fact]
    public async Task The_day_a_date_may_not_pass_is_the_UTC_day_whatever_the_servers_time_zone()
    {
        var scene = await SceneAsync();
        var request = await ElderVisitAsync(scene);

        // Midday UTC on the 20th is already the 21st in New Zealand: the one "today" of the app is still the 20th.
        Clock.SetLocalTimeZone(TimeZoneInfo.FindSystemTimeZoneById("Pacific/Auckland"));

        await Assert.ThrowsAsync<InvalidConnectionException>(() => Log(scene, scene.OlgaLogin).LogAsync(request with { Date = Today.AddDays(1) }));
        await Log(scene, scene.OlgaLogin).LogAsync(request with { Date = Today });
    }

    private async Task<(int? Arrival, int? Departure, bool ByCaregiver, string? Note)> StoredAsync(LogScene scene, int connectionId)
    {
        await using var context = scene.Church.Context();
        var connection = await context.Connections.SingleAsync(c => c.Id == connectionId);
        return (connection.ArrivalFace, connection.DepartureFace, connection.MoodEnteredByCaregiver, connection.Note);
    }

    [Fact]
    public async Task Mood_on_a_completed_Visit_is_stored_and_one_face_alone_is_stored_as_one_face()
    {
        var scene = await SceneAsync();
        var request = await ElderVisitAsync(scene);

        var both = await Log(scene, scene.OlgaLogin).LogAsync(request with { ArrivalFace = 2, DepartureFace = 4 });
        var one = await Log(scene, scene.OlgaLogin).LogAsync(request with { ArrivalFace = 3 });

        Assert.Equal((2, 4), ((await StoredAsync(scene, both.ConnectionId)).Arrival, (await StoredAsync(scene, both.ConnectionId)).Departure));
        var alone = await StoredAsync(scene, one.ConnectionId);
        Assert.Equal(3, alone.Arrival);
        Assert.Null(alone.Departure);
    }

    [Fact]
    public async Task Mood_sent_with_a_Kind_that_does_not_offer_it_is_not_stored()
    {
        var scene = await SceneAsync();

        var saved = await Log(scene, scene.OlgaLogin).LogAsync((await ElderVisitAsync(scene, kind: "Card")) with { ArrivalFace = 5, DepartureFace = 5 });

        var stored = await StoredAsync(scene, saved.ConnectionId);
        Assert.Null(stored.Arrival);
        Assert.Null(stored.Departure);
    }

    [Theory]
    [InlineData(Outcome.Attempted)]
    [InlineData(Outcome.Declined)]
    public async Task Mood_sent_with_an_Outcome_that_is_not_Completed_is_not_stored(Outcome outcome)
    {
        var scene = await SceneAsync();

        var saved = await Log(scene, scene.OlgaLogin).LogAsync((await ElderVisitAsync(scene, outcome)) with { ArrivalFace = 5, DepartureFace = 1 });

        var stored = await StoredAsync(scene, saved.ConnectionId);
        Assert.Null(stored.Arrival);
        Assert.Null(stored.Departure);
    }

    [Fact]
    public async Task A_face_outside_one_to_five_is_refused()
    {
        var scene = await SceneAsync();

        await Assert.ThrowsAsync<InvalidConnectionException>(
            async () => await Log(scene, scene.OlgaLogin).LogAsync((await ElderVisitAsync(scene)) with { ArrivalFace = 6 }));
    }

    [Fact]
    public async Task Mood_logged_by_a_Coordinator_for_another_Caregiver_is_secondhand_and_Mood_logged_by_the_Caregiver_is_not()
    {
        var scene = await SceneAsync();

        var onBehalf = await Log(scene, scene.OlgaLogin).LogAsync((await ElderVisitAsync(scene, caregiver: scene.Quin)) with { ArrivalFace = 4 });
        var own = await Log(scene, scene.QuinLogin).LogAsync((await ElderVisitAsync(scene, caregiver: scene.Quin)) with { ArrivalFace = 4 });

        Assert.False((await StoredAsync(scene, onBehalf.ConnectionId)).ByCaregiver);
        Assert.True((await StoredAsync(scene, own.ConnectionId)).ByCaregiver);
    }

    [Fact]
    public async Task A_Note_sent_while_Notes_are_off_is_not_stored_and_is_stored_when_they_are_on()
    {
        var scene = await SceneAsync();
        var request = (await ElderVisitAsync(scene)) with { Note = "Prefers the morning." };

        var off = await Log(scene, scene.OlgaLogin).LogAsync(request);
        await using (var context = scene.Church.Context())
        {
            var church = await context.Churches.SingleAsync(c => c.Id == scene.Church.Id);
            church.NotesEnabled = true;
            await context.SaveChangesAsync();
        }

        var on = await Log(scene, scene.OlgaLogin).LogAsync(request);

        Assert.Null((await StoredAsync(scene, off.ConnectionId)).Note);
        Assert.Equal("Prefers the morning.", (await StoredAsync(scene, on.ConnectionId)).Note);
    }

    [Fact]
    public async Task A_completed_Connection_logged_from_a_Need_closes_it_and_the_Team_is_the_Needs()
    {
        var scene = await SceneAsync();
        var needId = await AddNeedAsync(scene.Church, scene.Mabel, scene.Committee, "Need", Today.AddDays(-3));
        var request = await NeedVisitAsync(scene, needId, Outcome.Completed);

        var saved = await Log(scene, scene.PimLogin).LogAsync(request);

        Assert.Equal(needId, saved.ClosedNeedId);
        Assert.Equal(scene.Committee, saved.TeamId);
        Assert.DoesNotContain(needId, await OpenNeedIdsAsync(scene.Church));
    }

    [Theory]
    [InlineData(Outcome.Attempted)]
    [InlineData(Outcome.Declined)]
    public async Task An_attempted_or_declined_Connection_logged_from_a_Need_leaves_it_open(Outcome outcome)
    {
        var scene = await SceneAsync();
        var needId = await AddNeedAsync(scene.Church, scene.Mabel, scene.Committee, "Need", Today.AddDays(-3));

        var saved = await Log(scene, scene.PimLogin).LogAsync(await NeedVisitAsync(scene, needId, outcome));

        Assert.Null(saved.ClosedNeedId);
        Assert.Contains(needId, await OpenNeedIdsAsync(scene.Church));
    }

    [Fact]
    public async Task A_completed_Connection_with_the_same_Person_and_Reason_that_was_not_logged_from_the_Need_leaves_it_open()
    {
        var scene = await SceneAsync();
        var needId = await AddNeedAsync(scene.Church, scene.Mabel, scene.Committee, "Need", Today.AddDays(-3));
        var request = (await NeedVisitAsync(scene, needId, Outcome.Completed)) with { NeedId = null, TeamId = scene.Committee };

        var saved = await Log(scene, scene.PimLogin).LogAsync(request);

        Assert.Null(saved.ClosedNeedId);
        Assert.Contains(needId, await OpenNeedIdsAsync(scene.Church));
    }

    private async Task<LogConnectionRequest> NeedVisitAsync(LogScene scene, int needId, Outcome outcome) =>
        new([scene.Mabel], scene.Pim, Today, await scene.Church.KindIdAsync("Visit"), await scene.Church.ReasonIdAsync("Need"), outcome, null, null, null, null, needId, null);

    [Fact]
    public async Task A_Connection_logged_from_a_Rule_records_the_Rules_Team_whatever_Team_was_sent()
    {
        var scene = await SceneAsync();

        var saved = await Log(scene, scene.QuinLogin).LogAsync((await ElderVisitAsync(scene, caregiver: scene.Quin)) with { TeamId = scene.Committee });

        Assert.Equal(scene.Elders, saved.TeamId);
    }

    [Fact]
    public async Task A_Connection_logged_from_neither_records_the_Team_sent_when_the_Caregiver_is_on_it()
    {
        var scene = await SceneAsync();
        var request = (await ElderVisitAsync(scene, caregiver: scene.Quin)) with { RuleId = null, TeamId = scene.Committee };

        var saved = await Log(scene, scene.QuinLogin).LogAsync(request);

        Assert.Equal(scene.Committee, saved.TeamId);
    }

    [Fact]
    public async Task A_Connection_logged_from_neither_is_refused_with_no_Team_or_with_a_Team_the_Caregiver_is_not_on()
    {
        var scene = await SceneAsync();
        var request = (await ElderVisitAsync(scene, caregiver: scene.Quin)) with { RuleId = null };

        await Assert.ThrowsAsync<InvalidConnectionException>(() => Log(scene, scene.QuinLogin).LogAsync(request with { TeamId = null }));
        await Assert.ThrowsAsync<InvalidConnectionException>(() => Log(scene, scene.QuinLogin).LogAsync(request with { TeamId = scene.Pastor }));
    }

    [Fact]
    public async Task A_Viewer_who_is_not_a_Caregiver_is_refused()
    {
        var scene = await SceneAsync();

        await Assert.ThrowsAsync<NotPermittedException>(
            async () => await Log(scene, scene.SamLogin).LogAsync(await ElderVisitAsync(scene, caregiver: scene.Sam)));
    }

    [Fact]
    public async Task A_Caregiver_with_a_Login_who_coordinates_no_Team_logs_for_themselves_on_any_Role_and_is_refused_for_another_Caregiver()
    {
        var scene = await SceneAsync();
        // A Person has at most one Login, so the scene's own Logins for these two Caregivers are unlinked to give them the ones below.
        await using (var context = scene.Church.Context())
        {
            foreach (var login in await context.Logins.Where(l => l.PersonId == scene.Quin || l.PersonId == scene.Rue).ToListAsync())
            {
                login.PersonId = null;
            }

            await context.SaveChangesAsync();
        }

        var custom = await AddLoginAsync(scene.Church, "rue.custom@example.org", personId: scene.Rue, roleId: await AddCustomRoleAsync(scene.Church, "Custom rue", Permission.SeeInsights));
        var viewer = await AddLoginAsync(scene.Church, "quin2@example.org", personId: scene.Quin);

        await Log(scene, viewer).LogAsync(await ElderVisitAsync(scene, caregiver: scene.Quin));
        await Log(scene, custom).LogAsync((await ElderVisitAsync(scene, caregiver: scene.Rue)) with { RuleId = null, TeamId = scene.Pastor });
        await Assert.ThrowsAsync<NotPermittedException>(async () => await Log(scene, viewer).LogAsync(await ElderVisitAsync(scene, caregiver: scene.Olga)));
    }

    [Fact]
    public async Task A_Coordinator_may_log_for_a_Caregiver_of_their_Team_and_is_refused_for_a_Caregiver_who_is_only_on_another_Team()
    {
        var scene = await SceneAsync();

        await Log(scene, scene.OlgaLogin).LogAsync(await ElderVisitAsync(scene, caregiver: scene.Quin));
        await Assert.ThrowsAsync<NotPermittedException>(async () => await Log(scene, scene.OlgaLogin).LogAsync(await ElderVisitAsync(scene, caregiver: scene.Rue)));
        await Assert.ThrowsAsync<NotPermittedException>(async () => await Log(scene, scene.OlgaLogin).LogAsync(await ElderVisitAsync(scene, caregiver: scene.Pim)));
    }

    [Fact]
    public async Task An_Admin_may_log_for_any_Caregiver()
    {
        var scene = await SceneAsync();

        await Log(scene, scene.AdminLogin).LogAsync(await ElderVisitAsync(scene, caregiver: scene.Rue));
        await Log(scene, scene.AdminLogin).LogAsync(await ElderVisitAsync(scene, caregiver: scene.Pim));
    }

    [Fact]
    public async Task Who_logged_it_is_recorded_and_an_audit_row_is_written()
    {
        var scene = await SceneAsync();

        var saved = await Log(scene, scene.OlgaLogin).LogAsync(await ElderVisitAsync(scene, caregiver: scene.Quin));

        await using var context = scene.Church.Context();
        var connection = await context.Connections.SingleAsync(c => c.Id == saved.ConnectionId);
        var audit = await context.AuditEntries.SingleAsync(e => e.RecordType == "Connection" && e.RecordId == saved.ConnectionId && e.Action == AuditAction.Added);
        Assert.Equal(scene.OlgaLogin, connection.LoggedByLoginId);
        Assert.Equal(scene.OlgaLogin, audit.LoginId);
    }

    [Fact]
    public async Task A_retired_Kind_is_refused()
    {
        var scene = await SceneAsync();
        var request = await ElderVisitAsync(scene, kind: "Message");
        await using (var context = scene.Church.Context())
        {
            (await context.Kinds.SingleAsync(k => k.Name == "Message")).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        await Assert.ThrowsAsync<InvalidConnectionException>(() => Log(scene, scene.OlgaLogin).LogAsync(request));
    }
}
