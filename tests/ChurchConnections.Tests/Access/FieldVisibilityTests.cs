using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Access;

/// <summary>
/// Field privacy as the Services see it: the church's real settings and Teams in PostgreSQL, asked through
/// <see cref="IGetFieldVisibilityService"/> and the scope every read Service uses.
/// </summary>
public class FieldVisibilityTests : AccessTest
{
    private static Task<FieldVisibility> VisibilityAsync(IServiceProvider scope, FieldContext context, int? personId = null) =>
        scope.GetRequiredService<IGetFieldVisibilityService>().GetAsync(context, personId);

    private async Task<(TestChurch Church, int Coordinator, int CoordinatorLogin, int Team)> ChurchWithViewerCoordinatorAsync()
    {
        var church = await NewChurchAsync();
        var coordinator = await church.AddPersonAsync("Tess", "Willowbank");
        var team = await church.AddTeamAsync("We Care Committee Copy", TeamType.Committee, coordinator);
        var login = await AddLoginAsync(church, "tess@example.org", personId: coordinator);
        return (church, coordinator, login, team);
    }

    private static async Task OpenAsync(TestChurch church, BuiltInField field, string roleName)
    {
        await using var context = church.Context();
        var roleId = await context.Roles.Where(r => r.Name == roleName).Select(r => r.Id).SingleAsync();
        var privacy = await context.FieldPrivacies.Include(p => p.Roles).SingleAsync(p => p.BuiltInField == field);
        privacy.Roles.Add(new FieldPrivacyRole { RoleId = roleId });
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task A_new_churchs_Viewer_sees_none_of_the_private_fields_and_an_Admin_sees_every_one_on_screen()
    {
        var church = await NewChurchAsync();
        var viewer = await AddLoginAsync(church, "viewer@example.org");

        var asViewer = await VisibilityAsync(As(church.Id, viewer), FieldContext.Screen);
        var asAdmin = await VisibilityAsync(AsAdmin(church), FieldContext.Screen);

        Assert.False(asViewer.Mood || asViewer.Reason || asViewer.Circumstance || asViewer.SensitiveInFull || asViewer.Note);
        Assert.False(asViewer.NotesEnabled);
        Assert.True(asAdmin.Mood && asAdmin.Reason && asAdmin.Circumstance && asAdmin.SensitiveInFull);
        Assert.False(asAdmin.Note);
    }

    [Fact]
    public async Task A_new_churchs_Viewer_who_coordinates_a_Team_sees_Reason_Circumstance_and_Mood_Sensitive_included_for_that_Teams_Persons()
    {
        var (church, coordinator, login, team) = await ChurchWithViewerCoordinatorAsync();
        var visitee = await church.AddPersonAsync("Uma", "Yarrowfield");
        await using (var context = church.Context())
        {
            context.Needs.Add(new Need
            {
                PersonId = visitee, TeamId = team, ReasonId = await church.ReasonIdAsync("Need"), Text = "A meal after surgery",
                RaisedOn = new DateOnly(2026, 12, 10), RaisedByLoginId = church.AdminLoginId,
            });
            await context.SaveChangesAsync();
        }

        var onTeam = await VisibilityAsync(As(church.Id, login), FieldContext.Screen, visitee);
        var offTeam = await VisibilityAsync(As(church.Id, login), FieldContext.Screen, await church.AddPersonAsync("Vic", "Zephyrdale"));
        var roleAlone = await VisibilityAsync(As(church.Id, login), FieldContext.Screen);

        Assert.True(onTeam.Reason && onTeam.Circumstance && onTeam.Mood && onTeam.SensitiveInFull);
        Assert.False(onTeam.Note);
        Assert.False(offTeam.Reason || offTeam.Circumstance || offTeam.Mood || offTeam.SensitiveInFull);
        Assert.False(roleAlone.Reason || roleAlone.Mood);
        Assert.True(coordinator > 0);
    }

    [Fact]
    public async Task A_Person_whose_only_tie_to_the_Team_was_a_Need_is_seen_through_the_column_while_it_is_open_and_not_once_it_closes_and_again_when_it_reopens()
    {
        var (church, _, login, team) = await ChurchWithViewerCoordinatorAsync();
        var visitee = await church.AddPersonAsync("Wyn", "Alderbrook");
        int needId;
        await using (var context = church.Context())
        {
            var need = new Need
            {
                PersonId = visitee, TeamId = team, ReasonId = await church.ReasonIdAsync("Need"), Text = "A lift to church",
                RaisedOn = new DateOnly(2026, 12, 10), RaisedByLoginId = church.AdminLoginId,
            };
            context.Needs.Add(need);
            await context.SaveChangesAsync();
            needId = need.Id;
        }

        async Task<bool> SeesReasonAsync() => (await VisibilityAsync(As(church.Id, login), FieldContext.Screen, visitee)).Reason;
        async Task CloseAsync(DateOnly? on)
        {
            await using var context = church.Context();
            var need = await context.Needs.SingleAsync(n => n.Id == needId);
            need.ClosedOn = on;
            need.ClosedByLoginId = on is null ? null : church.AdminLoginId;
            await context.SaveChangesAsync();
        }

        Assert.True(await SeesReasonAsync());
        await CloseAsync(new DateOnly(2026, 12, 15));
        Assert.False(await SeesReasonAsync());
        await CloseAsync(null);
        Assert.True(await SeesReasonAsync());
    }

    [Fact]
    public async Task A_Need_satisfied_by_a_completed_Connection_no_longer_ties_the_Person_to_the_Team()
    {
        var (church, coordinator, login, team) = await ChurchWithViewerCoordinatorAsync();
        var visitee = await church.AddPersonAsync("Xan", "Beechholm");
        await using (var context = church.Context())
        {
            var need = new Need
            {
                PersonId = visitee, TeamId = team, ReasonId = await church.ReasonIdAsync("Need"), Text = "A phone call",
                RaisedOn = new DateOnly(2026, 12, 10), RaisedByLoginId = church.AdminLoginId,
            };
            context.Needs.Add(need);
            await context.SaveChangesAsync();
            context.Connections.Add(new Connection
            {
                Date = new DateOnly(2026, 12, 12), CaregiverId = coordinator, KindId = await church.KindIdAsync("Call"),
                ReasonId = await church.ReasonIdAsync("Need"), Outcome = Outcome.Completed, TeamId = team, NeedId = need.Id,
                LoggedByLoginId = church.AdminLoginId, LoggedAt = Clock.GetUtcNow(),
                Visitees = [new ConnectionVisitee { PersonId = visitee }],
            });
            await context.SaveChangesAsync();
        }

        Assert.False((await VisibilityAsync(As(church.Id, login), FieldContext.Screen, visitee)).Reason);
    }

    [Fact]
    public async Task A_Person_a_Rule_of_the_Team_covers_and_a_Person_in_a_Household_a_Household_Rule_covers_are_on_the_Team()
    {
        var church = await NewChurchAsync();
        var coordinator = await church.AddPersonAsync("Yara", "Cinderfield");
        var elders = await church.TeamIdAsync("Elders");
        var weCare = await church.TeamIdAsync("We Care Committee");
        await using (var context = church.Context())
        {
            // The example Teams have no Coordinator: make the Person a Caregiver of both and the Coordinator of each.
            foreach (var teamId in new[] { elders, weCare })
            {
                var team = await context.Teams.SingleAsync(t => t.Id == teamId);
                team.Caregivers.Add(new TeamCaregiver { PersonId = coordinator, Position = 1 });
                await context.SaveChangesAsync();
                team.CoordinatorId = coordinator;
                await context.SaveChangesAsync();
            }
        }

        var household = await church.AddHouseholdAsync("Dunmoor");
        var member = await church.AddPersonAsync("Zed", "Dunmoor", household);
        var spouse = await church.AddPersonAsync("Ada", "Dunmoor", household, status: "Inactive");
        var homeBound = await church.AddPersonAsync("Bo", "Stonebridge");
        var notCovered = await church.AddPersonAsync("Cam", "Linnet");
        await using (var context = church.Context())
        {
            context.Circumstances.Add(new Circumstance
            {
                PersonId = homeBound, CircumstanceTypeId = await church.CircumstanceTypeIdAsync("Home bound"), StartDate = new DateOnly(2026, 11, 1),
            });
            await context.SaveChangesAsync();
        }

        var login = await AddLoginAsync(church, "yara@example.org", personId: coordinator);
        var processor = As(church.Id, login).GetRequiredService<IGetPersonIdsOnTeamsProcessor>();

        var onTeams = await processor.GetAsync([elders, weCare]);

        // The Elders' Household Rule covers the Household of any covered Member, so even a Person with another status.
        Assert.Contains(member, onTeams);
        Assert.Contains(spouse, onTeams);
        Assert.Contains(homeBound, onTeams);
        Assert.Contains(coordinator, onTeams);
        var onlyWeCare = await processor.GetAsync([weCare]);
        Assert.Contains(homeBound, onlyWeCare);
        Assert.DoesNotContain(spouse, onlyWeCare);
        Assert.DoesNotContain(notCovered, onlyWeCare);
        Assert.DoesNotContain(homeBound, await processor.GetAsync([]));
    }

    [Fact]
    public async Task Notes_are_off_until_the_Admin_turns_them_on_and_then_follow_the_field()
    {
        var church = await NewChurchAsync();
        var viewer = await AddLoginAsync(church, "viewer@example.org");
        await OpenAsync(church, BuiltInField.Note, "Viewer");
        Assert.False((await VisibilityAsync(As(church.Id, viewer), FieldContext.Screen)).Note);

        await using (var context = church.Context())
        {
            (await context.Churches.SingleAsync(c => c.Id == church.Id)).NotesEnabled = true;
            await context.SaveChangesAsync();
        }

        var on = await VisibilityAsync(As(church.Id, viewer), FieldContext.Screen);
        Assert.True(on.NotesEnabled);
        Assert.True(on.Note);
    }

    [Fact]
    public async Task Print_follows_the_print_flag_for_every_Role_and_starts_with_only_Reason_and_Circumstance_marked()
    {
        var church = await NewChurchAsync();
        var viewer = await AddLoginAsync(church, "viewer@example.org");
        foreach (var field in new[] { BuiltInField.Reason, BuiltInField.Circumstance, BuiltInField.Mood, BuiltInField.SensitiveItems })
        {
            await OpenAsync(church, field, "Viewer");
        }

        var screen = await VisibilityAsync(As(church.Id, viewer), FieldContext.Screen);
        var print = await VisibilityAsync(As(church.Id, viewer), FieldContext.Print);
        var adminPrint = await VisibilityAsync(AsAdmin(church), FieldContext.Print);

        Assert.True(screen.Mood && screen.SensitiveInFull);
        Assert.True(print.Reason && print.Circumstance);
        Assert.False(print.Mood);
        Assert.False(print.SensitiveInFull);
        Assert.True(adminPrint.Reason && adminPrint.Circumstance);
        Assert.False(adminPrint.Mood);
        Assert.False(adminPrint.SensitiveInFull);
    }

    [Fact]
    public async Task A_Custom_field_is_visible_only_to_the_Roles_it_was_opened_to()
    {
        var church = await NewChurchAsync();
        var viewer = await AddLoginAsync(church, "viewer@example.org");
        int definitionId;
        await using (var context = church.Context())
        {
            var definition = new CustomFieldDefinition { Name = "Envelope number", DataType = CustomFieldDataType.Text };
            context.CustomFieldDefinitions.Add(definition);
            await context.SaveChangesAsync();
            definitionId = definition.Id;
            var adminRole = await context.Roles.SingleAsync(r => r.Name == "Admin");
            context.FieldPrivacies.Add(new FieldPrivacy
            {
                CustomFieldDefinitionId = definition.Id, MayPrint = false, TeamCoordinatorSees = false,
                Roles = [new FieldPrivacyRole { RoleId = adminRole.Id }],
            });
            await context.SaveChangesAsync();
        }

        Assert.DoesNotContain(definitionId, (await VisibilityAsync(As(church.Id, viewer), FieldContext.Screen)).VisibleCustomFieldIds);
        Assert.Contains(definitionId, (await VisibilityAsync(AsAdmin(church), FieldContext.Screen)).VisibleCustomFieldIds);
        Assert.DoesNotContain(definitionId, (await VisibilityAsync(AsAdmin(church), FieldContext.Print)).VisibleCustomFieldIds);
    }

    [Fact]
    public async Task With_no_current_Login_the_visibility_Service_refuses()
    {
        var church = await NewChurchAsync();

        await Assert.ThrowsAsync<NotPermittedException>(() => VisibilityAsync(As(church.Id, null), FieldContext.Screen));
    }
}
