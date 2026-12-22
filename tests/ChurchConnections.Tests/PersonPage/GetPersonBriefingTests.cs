using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Person;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.PersonPage;

/// <summary>What the Person page's briefing says: Rules, Uncovered, Needs, Last seen, Household, Preference and the Caregiver part.</summary>
public class GetPersonBriefingTests : PersonPageTest
{
    private sealed record Scene(TestChurch Church, int Olga, int Pim, int Rue, int Solo);

    /// <summary>The Ashdown Household (Olga and Pim, both Members), Rue the Caregiver on Elders and We Care Committee, and Solo alone.</summary>
    private async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var household = await church.AddHouseholdAsync("Ashdown");
        var olga = await church.AddPersonAsync("Olga", "Ashdown", household);
        var pim = await church.AddPersonAsync("Pim", "Ashdown", household);
        var rue = await church.AddPersonAsync("Rue", "Dunmere");
        var solo = await church.AddPersonAsync("Sol", "Wainwright");
        await AddCaregiverAsync(church, "Elders", rue);
        await AddCaregiverAsync(church, "We Care Committee", rue);
        return new Scene(church, olga, pim, rue, solo);
    }

    [Fact]
    public async Task A_Person_covered_by_two_Rules_gets_two_entries_most_urgent_first_with_state_due_date_and_last_completed_Connection()
    {
        var scene = await SceneAsync();
        await AddCircumstanceAsync(scene.Church, scene.Olga, "Home bound");
        Clock.Advance(TimeSpan.FromDays(40));

        var overdue = await PageAsync(AsAdmin(scene.Church), scene.Olga);

        Assert.Equal(["Monthly home bound visit", "Yearly Elder visit"], overdue.Rules.Select(r => r.RuleName));
        var monthly = overdue.Rules[0];
        Assert.Equal(CareState.Overdue, monthly.State);
        Assert.Equal(new DateOnly(2027, 1, 19), monthly.Due);
        Assert.Equal(-10, monthly.DaysUntilDue);
        Assert.Equal("We Care Committee", monthly.TeamName);
        Assert.Null(monthly.LastCompletedOn);
        Assert.Equal(CareState.Current, overdue.Rules[1].State);
        Assert.Equal(new DateOnly(2027, 12, 20), overdue.Rules[1].Due);

        await AddConnectionAsync(scene.Church, scene.Rue, "We Care Committee", new DateOnly(2027, 1, 5), [scene.Olga]);
        var dueSoon = (await PageAsync(AsAdmin(scene.Church), scene.Olga)).Rules[0];

        Assert.Equal(CareState.DueSoon, dueSoon.State);
        Assert.Equal(6, dueSoon.DaysUntilDue);
        Assert.Equal(new DateOnly(2027, 1, 5), dueSoon.LastCompletedOn);
        Assert.Equal("Rue Dunmere", dueSoon.LastCompletedBy!.Name);
    }

    [Fact]
    public async Task A_completed_Connection_still_counts_for_a_Household_Rule_after_its_only_Visitee_in_the_Household_was_deleted()
    {
        var scene = await SceneAsync();
        Clock.Advance(TimeSpan.FromDays(400));
        var visited = DateOnly.FromDateTime(Clock.GetUtcNow().UtcDateTime).AddDays(-10);
        await AddConnectionAsync(scene.Church, scene.Rue, "Elders", visited, [scene.Olga], reason: "Elder visit");
        await using (var context = scene.Church.Context())
        {
            (await context.Persons.SingleAsync(p => p.Id == scene.Olga)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var entry = (await PageAsync(AsAdmin(scene.Church), scene.Pim)).Rules.Single(r => r.RuleName == "Yearly Elder visit");

        Assert.Equal(CareState.Current, entry.State);
        Assert.Equal(visited, entry.LastCompletedOn);
    }

    [Fact]
    public async Task A_Person_covered_only_through_a_Household_Rule_gets_that_Rule_marked_as_a_Household_Rule()
    {
        var scene = await SceneAsync();

        var page = await PageAsync(AsAdmin(scene.Church), scene.Pim);

        var entry = Assert.Single(page.Rules);
        Assert.True(entry.IsHousehold);
        Assert.Equal("Yearly Elder visit", entry.RuleName);
        Assert.Equal("Elders", entry.TeamName);
        Assert.False(page.IsUncovered);
    }

    [Fact]
    public async Task A_Person_with_an_active_Membership_status_and_no_covering_Rule_is_reported_Uncovered()
    {
        var scene = await SceneAsync();
        var attender = await scene.Church.AddPersonAsync("Ann", "Brook", status: "Regular attender");
        var inactive = await scene.Church.AddPersonAsync("Ivo", "Cole", status: "Inactive");

        var uncovered = await PageAsync(AsAdmin(scene.Church), attender);
        var notActive = await PageAsync(AsAdmin(scene.Church), inactive);

        Assert.Empty(uncovered.Rules);
        Assert.True(uncovered.IsUncovered);
        Assert.False(notActive.IsUncovered);
    }

    [Fact]
    public async Task Last_seen_ignores_attempted_and_declined_Connections_and_counts_Connections_from_any_Team()
    {
        var scene = await SceneAsync();
        await AddConnectionAsync(scene.Church, scene.Rue, "Elders", new DateOnly(2026, 12, 10), [scene.Solo], reason: "Elder visit");
        await AddConnectionAsync(scene.Church, scene.Rue, "We Care Committee", new DateOnly(2026, 12, 15), [scene.Solo], outcome: Outcome.Attempted);
        await AddConnectionAsync(scene.Church, scene.Rue, "We Care Committee", new DateOnly(2026, 12, 18), [scene.Solo], outcome: Outcome.Declined);

        var seen = (await PageAsync(AsAdmin(scene.Church), scene.Solo)).LastSeen!;

        Assert.Equal(new DateOnly(2026, 12, 10), seen.Date);
        Assert.Equal("Visit", seen.KindName);
        Assert.Equal("Rue Dunmere", seen.Caregiver.Name);
        Assert.Equal("Elders", seen.TeamName);
    }

    [Fact]
    public async Task A_Person_never_seen_has_no_Last_seen()
    {
        var scene = await SceneAsync();

        Assert.Null((await PageAsync(AsAdmin(scene.Church), scene.Olga)).LastSeen);
    }

    [Fact]
    public async Task A_Person_in_a_Household_of_one_gets_no_other_members_and_in_a_Household_of_several_gets_the_others_and_not_themselves()
    {
        var scene = await SceneAsync();

        var alone = await PageAsync(AsAdmin(scene.Church), scene.Solo);
        var shared = await PageAsync(AsAdmin(scene.Church), scene.Olga);

        Assert.Empty(alone.HouseholdMembers);
        var member = Assert.Single(shared.HouseholdMembers);
        Assert.Equal(scene.Pim, member.Id);
        Assert.Equal("Member", member.MembershipStatus);
        Assert.Equal("Ashdown", shared.HouseholdName);
    }

    [Fact]
    public async Task Contact_details_are_each_absent_when_there_is_none_on_file()
    {
        var scene = await SceneAsync();
        await using (var context = scene.Church.Context())
        {
            var olga = await context.Persons.FindAsync(scene.Olga);
            olga!.Phone = "555-0100";
            await context.SaveChangesAsync();
        }

        var withPhone = await PageAsync(AsAdmin(scene.Church), scene.Olga);
        var without = await PageAsync(AsAdmin(scene.Church), scene.Pim);

        Assert.Equal("555-0100", withPhone.Phone);
        Assert.Equal("1 Invented Lane", withPhone.Address);
        Assert.Null(without.Phone);
        Assert.Null(without.Email);
    }

    [Fact]
    public async Task A_Person_on_no_Team_gets_no_Caregiver_part_and_a_Caregiver_gets_their_Teams_Standing_assignments_and_current_Assignments()
    {
        var scene = await SceneAsync();
        await AddCircumstanceAsync(scene.Church, scene.Olga, "Home bound");
        var eldersId = await scene.Church.TeamIdAsync("Elders");
        var ruleId = await scene.Church.RuleIdAsync("Monthly home bound visit");
        await using (var context = scene.Church.Context())
        {
            context.StandingAssignments.Add(new StandingAssignment { TeamId = eldersId, CaregiverId = scene.Rue, HouseholdId = (await context.Persons.FindAsync(scene.Olga))!.HouseholdId, BeganOn = Today });
            context.Assignments.Add(new Assignment { CaregiverId = scene.Rue, RuleId = ruleId, PersonId = scene.Olga, MadeOn = Today, MadeByLoginId = scene.Church.AdminLoginId });
            await context.SaveChangesAsync();
        }

        var none = await PageAsync(AsAdmin(scene.Church), scene.Olga);
        var caregiver = (await PageAsync(AsAdmin(scene.Church), scene.Rue)).AsCaregiver!;

        Assert.Null(none.AsCaregiver);
        Assert.Equal(["Elders", "We Care Committee"], caregiver.Teams);
        var standing = Assert.Single(caregiver.StandingAssignments);
        Assert.Equal(("Elders", "The Ashdown household"), (standing.TeamName, standing.Description));
        var assignment = Assert.Single(caregiver.Assignments);
        Assert.Equal(("We Care Committee", "Olga Ashdown", "Monthly home bound visit"), (assignment.TeamName, assignment.Who, assignment.RuleName));
        Assert.False(assignment.IsNeed);
        Assert.Equal(scene.Olga, assignment.LinkPersonId);
    }

    [Fact]
    public async Task Who_is_going_names_the_assigned_Caregiver_and_says_when_it_is_the_caller_and_a_suggestion_is_made_only_when_no_one_is_going()
    {
        var scene = await SceneAsync();
        await AddCircumstanceAsync(scene.Church, scene.Olga, "Home bound");
        var ruleId = await scene.Church.RuleIdAsync("Monthly home bound visit");
        var rueLogin = await AddLoginAsync(scene.Church, "rue@example.org", personId: scene.Rue);
        Clock.Advance(TimeSpan.FromDays(40));

        var nobody = (await PageAsync(AsAdmin(scene.Church), scene.Olga)).Rules[0];
        await using (var context = scene.Church.Context())
        {
            context.Assignments.Add(new Assignment { CaregiverId = scene.Rue, RuleId = ruleId, PersonId = scene.Olga, MadeOn = Today, MadeByLoginId = scene.Church.AdminLoginId });
            await context.SaveChangesAsync();
        }

        var admin = (await PageAsync(AsAdmin(scene.Church), scene.Olga)).Rules[0];
        var rue = (await PageAsync(As(scene.Church, rueLogin), scene.Olga)).Rules[0];

        Assert.Null(nobody.Going);
        Assert.Equal("Rue Dunmere", nobody.Suggested!.Name);
        Assert.Equal("Rue Dunmere", admin.Going!.Name);
        Assert.False(admin.GoingIsCaller);
        Assert.Null(admin.Suggested);
        Assert.True(rue.GoingIsCaller);
    }

    [Fact]
    public async Task The_Preference_is_read_back_as_a_kind_and_a_named_Caregiver_and_is_absent_when_there_is_none()
    {
        var scene = await SceneAsync();
        Assert.Null((await PageAsync(AsAdmin(scene.Church), scene.Olga)).Preference);

        await AsAdmin(scene.Church).GetRequiredService<ISetPreferenceService>().SetAsync(scene.Olga, PreferenceKind.NamedCaregiver, scene.Rue);

        var preference = (await PageAsync(AsAdmin(scene.Church), scene.Olga)).Preference!;
        Assert.Equal(PreferenceKind.NamedCaregiver, preference.Kind);
        Assert.Equal("Rue Dunmere", preference.NamedCaregiver!.Name);
    }

    [Fact]
    public async Task An_unknown_Person_and_a_Person_of_another_church_both_return_not_found()
    {
        var scene = await SceneAsync();
        var other = await NewChurchAsync("Another Invented Church");
        var stranger = await other.AddPersonAsync("Zed", "Elsewhere");

        Assert.Null(await AsAdmin(scene.Church).GetRequiredService<IGetPersonService>().GetAsync(999_999));
        Assert.Null(await AsAdmin(scene.Church).GetRequiredService<IGetPersonService>().GetAsync(stranger));
        Assert.Null(await AsAdmin(scene.Church).GetRequiredService<IGetPersonTimelineService>().GetAsync(stranger));
    }
}
