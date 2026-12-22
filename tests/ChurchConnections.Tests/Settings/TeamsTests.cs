using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>The Teams section's Services: reading Teams, saving them, the Coordinator position and changing a Team's type.</summary>
public class TeamsTests : SettingsSectionsTest
{
    private sealed record Scene(TestChurch Church, int Ada, int Ben, int Cara, int Dev, int Team);

    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield");
        var ben = await church.AddPersonAsync("Ben", "Yarrowby");
        var cara = await church.AddPersonAsync("Cara", "Zellmoor");
        var dev = await church.AddPersonAsync("Dev", "Quillham", status: "Inactive");
        var team = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada, ben);
        return new Scene(church, ada, ben, cara, dev, team);
    }

    private static Task<SaveTeamResult> SaveAsync(IServiceProvider scope, TeamDraft draft) => scope.GetRequiredService<ISaveTeamService>().SaveAsync(draft);

    private static async Task<TeamDetails> TeamAsync(IServiceProvider scope, int teamId) =>
        (await scope.GetRequiredService<IGetTeamsService>().GetAsync()).Single(t => t.Id == teamId);

    private static TeamDraft DraftOf(TeamDetails team) =>
        new(team.Id, team.Name, team.Type, team.Coordinator?.PersonId, team.Caregivers.Select(c => c.PersonId).ToList());

    private static async Task AddStandingAssignmentsAsync(TestChurch church, int teamId, int caregiverId, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var household = await church.AddHouseholdAsync($"Standing{i}");
            await using var context = church.Context();
            context.StandingAssignments.Add(new StandingAssignment { TeamId = teamId, CaregiverId = caregiverId, HouseholdId = household, BeganOn = new DateOnly(2026, 1, 1) });
            await context.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task A_new_Team_is_listed_with_its_type_Coordinator_Caregivers_and_counts()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);

        var result = await SaveAsync(admin, new TeamDraft(null, "Prayer chain", TeamType.Standing, s.Cara, [s.Cara, s.Ada]));

        Assert.True(result.IsSaved);
        var team = await TeamAsync(admin, result.TeamId!.Value);
        Assert.Equal("Prayer chain", team.Name);
        Assert.Equal(TeamType.Standing, team.Type);
        Assert.Equal("Cara Zellmoor", team.Coordinator!.Name);
        Assert.Equal(["Cara Zellmoor", "Ada Wrenfield"], team.Caregivers.Select(c => c.Name).ToArray());
        Assert.Equal(0, team.RuleCount);
        Assert.Equal(0, team.StandingAssignmentCount);
    }

    [Fact]
    public async Task Teams_count_their_Rules_and_Standing_assignments()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);
        var elders = await s.Church.TeamIdAsync("Elders");
        await AddStandingAssignmentsAsync(s.Church, s.Team, s.Ada, 2);

        var teams = await admin.GetRequiredService<IGetTeamsService>().GetAsync();

        Assert.Equal(2, teams.Single(t => t.Id == s.Team).StandingAssignmentCount);
        Assert.Equal(1, teams.Single(t => t.Id == elders).RuleCount);
        Assert.Equal(2, teams.Single(t => t.Name == "Pastor").RuleCount);
    }

    [Fact]
    public async Task An_empty_name_and_a_name_another_Team_has_in_any_case_are_refused()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);

        var empty = await SaveAsync(admin, new TeamDraft(null, "   ", TeamType.Committee, null, []));
        var duplicate = await SaveAsync(admin, new TeamDraft(null, "test COMMITTEE", TeamType.Committee, null, []));
        var renamedToAnother = await SaveAsync(admin, DraftOf(await TeamAsync(admin, s.Team)) with { Name = "elders" });
        var keepsItsOwnName = await SaveAsync(admin, DraftOf(await TeamAsync(admin, s.Team)) with { Name = "TEST committee" });

        Assert.False(empty.IsSaved);
        Assert.Null(empty.TeamId);
        Assert.False(duplicate.IsSaved);
        Assert.False(renamedToAnother.IsSaved);
        Assert.True(keepsItsOwnName.IsSaved);
        Assert.Equal(4, (await admin.GetRequiredService<IGetTeamsService>().GetAsync()).Count);
    }

    [Fact]
    public async Task A_Coordinator_who_is_not_a_Caregiver_or_no_Coordinator_for_a_Team_that_has_one_is_refused()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);
        var before = await TeamAsync(admin, s.Team);

        var notACaregiver = await SaveAsync(admin, DraftOf(before) with { CoordinatorId = s.Cara });
        var noCoordinator = await SaveAsync(admin, DraftOf(before) with { CoordinatorId = null });
        var newWithoutCoordinatorChoice = await SaveAsync(admin, new TeamDraft(null, "Someone else", TeamType.Committee, s.Cara, [s.Ada]));

        Assert.False(notACaregiver.IsSaved);
        Assert.False(noCoordinator.IsSaved);
        Assert.False(newWithoutCoordinatorChoice.IsSaved);
        var after = await TeamAsync(admin, s.Team);
        Assert.Equal(before.Coordinator, after.Coordinator);
        Assert.Equal(before.Caregivers, after.Caregivers);
    }

    [Fact]
    public async Task The_first_Caregiver_added_to_a_Team_with_no_Coordinator_becomes_its_Coordinator()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);
        var empty = await SaveAsync(admin, new TeamDraft(null, "Greeters", TeamType.Committee, null, []));
        Assert.True(empty.IsSaved);
        Assert.Null((await TeamAsync(admin, empty.TeamId!.Value)).Coordinator);

        var added = await SaveAsync(admin, new TeamDraft(empty.TeamId, "Greeters", TeamType.Committee, null, [s.Ben, s.Cara]));

        Assert.True(added.IsSaved);
        var team = await TeamAsync(admin, empty.TeamId.Value);
        Assert.Equal(s.Ben, team.Coordinator!.PersonId);
        Assert.Equal(2, team.Caregivers.Count);
    }

    [Fact]
    public async Task The_same_Person_can_coordinate_two_Teams_and_a_Coordinator_needs_no_Login()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);

        var second = await SaveAsync(admin, new TeamDraft(null, "Second", TeamType.Standing, s.Ada, [s.Ada]));

        Assert.True(second.IsSaved);
        var teams = await admin.GetRequiredService<IGetTeamsService>().GetAsync();
        Assert.Equal(2, teams.Count(t => t.Coordinator?.PersonId == s.Ada));
    }

    [Fact]
    public async Task The_Coordinator_cannot_be_removed_until_another_Caregiver_is_chosen_and_a_removed_Caregiver_keeps_their_Connections()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);
        var visitee = await s.Church.AddPersonAsync("Fay", "Visitee");
        var connection = await s.Church.AddConnectionAsync(s.Ben, s.Team, new DateOnly(2026, 12, 1), visitee);
        var before = await TeamAsync(admin, s.Team);

        var removeCoordinator = await SaveAsync(admin, DraftOf(before) with { CaregiverIds = [s.Ben] });
        var removeOther = await SaveAsync(admin, DraftOf(before) with { CaregiverIds = [s.Ada] });
        var chooseAnotherThenRemove = await SaveAsync(admin, DraftOf(before) with { CoordinatorId = s.Ben, CaregiverIds = [s.Ben] });

        Assert.False(removeCoordinator.IsSaved);
        Assert.True(removeOther.IsSaved);
        Assert.True(chooseAnotherThenRemove.IsSaved);
        var after = await TeamAsync(admin, s.Team);
        Assert.Equal(s.Ben, after.Coordinator!.PersonId);
        Assert.Equal([s.Ben], after.Caregivers.Select(c => c.PersonId).ToArray());
        await using var context = s.Church.Context();
        Assert.Equal(s.Ben, (await context.Connections.SingleAsync(c => c.Id == connection)).CaregiverId);
    }

    [Fact]
    public async Task A_Caregiver_removed_and_added_again_is_on_the_Team_once()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);
        var before = await TeamAsync(admin, s.Team);

        await SaveAsync(admin, DraftOf(before) with { CaregiverIds = [s.Ada] });
        var again = await SaveAsync(admin, DraftOf(before));

        Assert.True(again.IsSaved);
        Assert.Equal([s.Ada, s.Ben], (await TeamAsync(admin, s.Team)).Caregivers.Select(c => c.PersonId).ToArray());
    }

    [Fact]
    public async Task A_Person_who_is_not_in_the_directory_cannot_be_made_a_Caregiver()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);
        var other = await NewChurchAsync("Another Church");
        var stranger = await other.AddPersonAsync("Sam", "Stranger");

        var result = await SaveAsync(admin, DraftOf(await TeamAsync(admin, s.Team)) with { CaregiverIds = [s.Ada, stranger] });

        Assert.False(result.IsSaved);
    }

    [Fact]
    public async Task Caregiver_candidates_are_the_active_Persons_in_order_of_name()
    {
        var s = await SceneAsync();

        var candidates = await CallAsAdmin(s.Church).GetRequiredService<IGetTeamCaregiverCandidatesService>().GetAsync();

        Assert.Equal(["Ada Wrenfield", "Ben Yarrowby", "Cara Zellmoor"], candidates.Select(c => c.Name).ToArray());
        Assert.DoesNotContain(candidates, c => c.PersonId == s.Dev);
    }

    [Fact]
    public async Task A_new_Coordinator_may_act_for_the_Team_at_once_and_the_former_one_may_not()
    {
        var s = await SceneAsync();
        var adaLogin = await AddLoginAsync(s.Church, "ada@example.org", personId: s.Ada);
        var benLogin = await AddLoginAsync(s.Church, "ben@example.org", personId: s.Ben);
        var otherTeam = await s.Church.AddTeamAsync("Other Committee", TeamType.Committee, s.Cara, s.Ada);
        var member = await s.Church.AddPersonAsync("Fay", "Visitee");
        var rule = await TeamRuleAsync(s.Church, s.Team);
        var target = new CareRowTarget(rule, member, null, null);

        await Call(s.Church, adaLogin).GetRequiredService<IMakeAssignmentService>().MakeAsync(s.Team, target, s.Ben);
        await Assert.ThrowsAsync<NotPermittedException>(() => Call(s.Church, benLogin).GetRequiredService<IMakeAssignmentService>().MakeAsync(s.Team, target, s.Ben));

        var admin = CallAsAdmin(s.Church);
        var changed = await SaveAsync(admin, DraftOf(await TeamAsync(admin, s.Team)) with { CoordinatorId = s.Ben });
        Assert.True(changed.IsSaved);

        await Call(s.Church, benLogin).GetRequiredService<IMakeAssignmentService>().MakeAsync(s.Team, target, s.Ada);
        await Assert.ThrowsAsync<NotPermittedException>(() => Call(s.Church, adaLogin).GetRequiredService<IMakeAssignmentService>().MakeAsync(s.Team, target, s.Ada));
        // Ben coordinates the first Team only: he has no say on the second.
        var otherRule = await TeamRuleAsync(s.Church, otherTeam);
        await Assert.ThrowsAsync<NotPermittedException>(() =>
            Call(s.Church, benLogin).GetRequiredService<IMakeAssignmentService>().MakeAsync(otherTeam, new CareRowTarget(otherRule, member, null, null), s.Cara));
        // An Admin may on every Team throughout.
        await admin.GetRequiredService<IMakeAssignmentService>().MakeAsync(otherTeam, new CareRowTarget(otherRule, member, null, null), s.Cara);
    }

    private static async Task<int> TeamRuleAsync(TestChurch church, int teamId)
    {
        var visit = await church.KindIdAsync("Visit");
        var member = await church.MembershipStatusIdAsync("Member");
        await using var context = church.Context();
        var rule = new Domain.Settings.Rule
        {
            Name = $"Monthly {teamId}", TeamId = teamId, Unit = Unit.Person, Continuity = Continuity.Any, IntervalDays = 30,
            TookEffectOn = new DateOnly(2025, 1, 1),
            AcceptedKinds = [new Domain.Settings.RuleAcceptedKind { KindId = visit }],
            CoveredMembershipStatuses = [new Domain.Settings.RuleCoveredMembershipStatus { MembershipStatusId = member }],
        };
        context.Rules.Add(rule);
        await context.SaveChangesAsync();
        return rule.Id;
    }

    [Fact]
    public async Task Changing_the_Coordinator_is_written_to_the_audit_table()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);

        await SaveAsync(admin, DraftOf(await TeamAsync(admin, s.Team)) with { CoordinatorId = s.Ben });

        await using var context = s.Church.Context();
        var entry = await context.AuditEntries.SingleAsync(e => e.RecordType == "Team" && e.RecordId == s.Team && e.Action == AuditAction.Changed);
                Assert.Contains("CoordinatorId", entry.AfterJson);
    }

    [Fact]
    public async Task Changing_Standing_to_Committee_keeps_every_Standing_assignment_and_changing_back_returns_the_same_ones()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);
        var standing = await SaveAsync(admin, new TeamDraft(null, "Visiting team", TeamType.Standing, s.Ada, [s.Ada, s.Ben]));
        var teamId = standing.TeamId!.Value;
        await AddStandingAssignmentsAsync(s.Church, teamId, s.Ada, 3);
        var idsBefore = await StandingIdsAsync(s.Church, teamId);

        await SaveAsync(admin, DraftOf(await TeamAsync(admin, teamId)) with { Type = TeamType.Committee });
        var asCommittee = await TeamAsync(admin, teamId);
        await SaveAsync(admin, DraftOf(asCommittee) with { Type = TeamType.Standing });

        Assert.Equal(TeamType.Committee, asCommittee.Type);
        Assert.Equal(3, asCommittee.StandingAssignmentCount);
        Assert.Equal(idsBefore, await StandingIdsAsync(s.Church, teamId));
        Assert.Equal(TeamType.Standing, (await TeamAsync(admin, teamId)).Type);
    }

    private static async Task<int[]> StandingIdsAsync(TestChurch church, int teamId)
    {
        await using var context = church.Context();
        return await context.StandingAssignments.Where(a => a.TeamId == teamId).OrderBy(a => a.Id).Select(a => a.Id).ToArrayAsync();
    }

    [Fact]
    public async Task The_Care_list_chooser_answers_by_the_Teams_type_even_when_its_Rules_suggest_the_other()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);
        var weCare = await s.Church.TeamIdAsync("We Care Committee");
        var details = await TeamAsync(admin, weCare);
        Assert.Equal(TeamType.Committee, details.Type);

        await SaveAsync(admin, DraftOf(details) with { Type = TeamType.Standing, CoordinatorId = details.Coordinator?.PersonId });

        var chooser = await admin.GetRequiredService<IGetCareListTeamsService>().GetAsync();
        var card = chooser.YourTeams.Concat(chooser.OtherTeams).Single(c => c.TeamId == weCare);
        Assert.Equal(TeamType.Standing, card.Type);
    }

    [Fact]
    public async Task The_preview_says_how_many_Standing_assignments_would_be_kept_restored_or_that_every_Household_starts_with_none()
    {
        var s = await SceneAsync();
        var admin = CallAsAdmin(s.Church);
        var preview = admin.GetRequiredService<IPreviewTeamTypeChangeService>();
        var standing = (await SaveAsync(admin, new TeamDraft(null, "Visiting team", TeamType.Standing, s.Ada, [s.Ada]))).TeamId!.Value;
        await AddStandingAssignmentsAsync(s.Church, standing, s.Ada, 3);

        var setsAside = await preview.PreviewAsync(standing, TeamType.Committee);
        var unchanged = await preview.PreviewAsync(standing, TeamType.Standing);
        var neverHad = await preview.PreviewAsync(s.Team, TeamType.Standing);
        await SaveAsync(admin, DraftOf(await TeamAsync(admin, standing)) with { Type = TeamType.Committee });
        var restores = await preview.PreviewAsync(standing, TeamType.Standing);

        Assert.Equal(TeamTypeChangeEffect.SetsAsideStanding, setsAside.Effect);
        Assert.Equal(3, setsAside.StandingAssignmentCount);
        Assert.Contains("3 Standing assignments", setsAside.Message);
        Assert.Equal(TeamTypeChangeEffect.None, unchanged.Effect);
        Assert.Null(unchanged.Message);
        Assert.Equal(TeamTypeChangeEffect.StartsWithNoCaregiver, neverHad.Effect);
        Assert.Contains("no Caregiver yet", neverHad.Message);
        Assert.Equal(TeamTypeChangeEffect.RestoresStanding, restores.Effect);
        Assert.Equal(3, restores.StandingAssignmentCount);
    }

    [Fact]
    public async Task A_Team_with_no_Standing_assignments_changing_to_Committee_has_nothing_to_warn_about()
    {
        var s = await SceneAsync();
        var standing = await s.Church.AddTeamAsync("Empty standing", TeamType.Standing, s.Ada);

        var preview = await CallAsAdmin(s.Church).GetRequiredService<IPreviewTeamTypeChangeService>().PreviewAsync(standing, TeamType.Committee);

        Assert.Equal(TeamTypeChangeEffect.None, preview.Effect);
    }

    [Fact]
    public async Task Another_churchs_Teams_are_never_returned_or_changed()
    {
        var s = await SceneAsync();
        var other = await NewChurchAsync("Another Church");
        var otherTeam = await other.AddTeamAsync("Their Team", TeamType.Committee);

        var mine = await CallAsAdmin(s.Church).GetRequiredService<IGetTeamsService>().GetAsync();
        var save = await SaveAsync(CallAsAdmin(s.Church), new TeamDraft(otherTeam, "Taken over", TeamType.Committee, null, []));

        Assert.DoesNotContain(mine, t => t.Id == otherTeam);
        Assert.False(save.IsSaved);
        await using var context = other.Context();
        Assert.Equal("Their Team", (await context.Teams.SingleAsync(t => t.Id == otherTeam)).Name);
    }

    [Fact]
    public async Task Every_Teams_Service_refuses_a_Viewer_a_custom_Role_and_a_Coordinator()
    {
        var s = await SceneAsync();
        var draft = DraftOf(await TeamAsync(CallAsAdmin(s.Church), s.Team));

        foreach (var (who, scope) in await NotAdminsAsync(s.Church))
        {
            var calls = new Dictionary<string, Func<Task>>
            {
                ["list"] = () => scope.GetRequiredService<IGetTeamsService>().GetAsync(),
                ["candidates"] = () => scope.GetRequiredService<IGetTeamCaregiverCandidatesService>().GetAsync(),
                ["preview"] = () => scope.GetRequiredService<IPreviewTeamTypeChangeService>().PreviewAsync(s.Team, TeamType.Standing),
                ["save"] = () => scope.GetRequiredService<ISaveTeamService>().SaveAsync(draft with { Name = "Hijacked" }),
            };

            foreach (var (name, call) in calls)
            {
                var refusal = await Record.ExceptionAsync(call);
                Assert.True(refusal is NotPermittedException, $"{who} calling {name} was not refused.");
            }
        }

        Assert.Equal("Test Committee", (await TeamAsync(CallAsAdmin(s.Church), s.Team)).Name);
    }
}
