using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Home;

/// <summary>The "To decide" part of Home: what has no one going, what is up for review, who is Uncovered and the Import.</summary>
public class HomeToDecideTests : HomeTest
{
    [Fact]
    public async Task A_Committee_Teams_entry_counts_only_Needs_Overdue_and_Due_soon_rows_with_no_Assignment_and_shows_the_first_three()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var team = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada);
        var rule = await AddRuleAsync(church, "Monthly visit", team);
        var unassigned = new List<int>();
        for (var i = 0; i < 3; i++)
        {
            var person = await church.AddPersonAsync($"Olga{i}", "Overdale");
            await church.AddConnectionAsync(ada, team, Today.AddDays(-40 - i), person);
            unassigned.Add(person);
        }

        var dueSoon = await church.AddPersonAsync("Eli", "Duesby");
        await church.AddConnectionAsync(ada, team, Today.AddDays(-25), dueSoon);
        var current = await church.AddPersonAsync("Fay", "Currant");
        await church.AddConnectionAsync(ada, team, Today.AddDays(-5), current);
        var assigned = await church.AddPersonAsync("Gus", "Goingto");
        await church.AddConnectionAsync(ada, team, Today.AddDays(-50), assigned);
        await AssignAsync(church, ada, rule, personId: assigned);
        var needPerson = await church.AddPersonAsync("Hope", "Needly");
        var need = await AddNeedAsync(church, needPerson, team, "Wants a visit");

        var entry = Single((await HomeAsync(church, await LoginForAsync(church, ada))).ToDecide!, "Test Committee");

        // Three overdue, one due soon, Hope (covered and never visited, so Overdue) and the Need.
        Assert.Equal(6, entry.Count);
        Assert.Equal(3, entry.Rows.Count);
        Assert.True(entry.Rows[0].IsNeed);
        Assert.Equal(need, entry.Rows[0].NeedId);
        Assert.Equal(CareState.Overdue, entry.Rows[1].State);
        Assert.DoesNotContain(entry.Rows, r => r.Name == "Gus Goingto" || r.Name == "Fay Currant");
    }

    [Fact]
    public async Task A_Committee_Teams_count_is_the_number_the_Team_chooser_shows()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var team = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada);
        await AddRuleAsync(church, "Monthly visit", team);
        var person = await church.AddPersonAsync("Olga", "Overdale");
        await church.AddConnectionAsync(ada, team, Today.AddDays(-40), person);
        await AddNeedAsync(church, person, team, "Wants a visit");
        var login = await LoginForAsync(church, ada);

        var home = await HomeAsync(church, login);
        var chooser = await Call(church, login).GetRequiredService<Abstractions.CareList.IGetCareListTeamsService>().GetAsync();

        Assert.Equal(chooser.YourTeams.Single(t => t.Name == "Test Committee").NoOneGoingCount, Single(home.ToDecide!, "Test Committee").Count);
    }

    [Fact]
    public async Task A_Standing_Teams_entry_counts_Households_with_no_Standing_assignment_whether_or_not_they_are_due()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var standing = await church.AddTeamAsync("Test Standing", TeamType.Standing, ada);
        await AddRuleAsync(church, "Household visit", standing, Unit.Household, coveredStatus: "Regular attender");
        var held = await church.AddHouseholdAsync("Held");
        var heldPerson = await church.AddPersonAsync("Hal", "Held", held, "Regular attender");
        await StandingAsync(church, standing, ada, held);
        var lateHousehold = await church.AddHouseholdAsync("Late");
        var late = await church.AddPersonAsync("Lia", "Late", lateHousehold, "Regular attender");
        await church.AddConnectionAsync(ada, standing, Today.AddDays(-40), late);
        var currentHousehold = await church.AddHouseholdAsync("Fresh");
        var fresh = await church.AddPersonAsync("Fen", "Fresh", currentHousehold, "Regular attender");
        await church.AddConnectionAsync(ada, standing, Today.AddDays(-5), fresh);
        await AddNeedAsync(church, late, standing, "A Need is not a Household without a Caregiver");
        await church.AddConnectionAsync(ada, standing, Today.AddDays(-5), heldPerson);

        var entry = Single((await HomeAsync(church, await LoginForAsync(church, ada))).ToDecide!, "Test Standing");

        Assert.Equal(2, entry.Count);
        Assert.Equal(["The Late household", "The Fresh household"], entry.Rows.Select(r => r.Name));
        Assert.All(entry.Rows, r => Assert.True(r.IsHousehold));
    }

    [Fact]
    public async Task A_Standing_Teams_count_is_the_number_the_Team_chooser_shows_and_includes_a_Need_for_a_Household_nobody_holds()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var standing = await church.AddTeamAsync("Test Standing", TeamType.Standing, ada);
        await AddRuleAsync(church, "Household visit", standing, Unit.Household, coveredStatus: "Regular attender");
        var lateHousehold = await church.AddHouseholdAsync("Late");
        var late = await church.AddPersonAsync("Lia", "Late", lateHousehold, "Regular attender");
        await church.AddConnectionAsync(ada, standing, Today.AddDays(-40), late);
        var needy = await church.AddPersonAsync("Ned", "Needy", status: "Inactive");
        var need = await AddNeedAsync(church, needy, standing, "Wants a visit");
        var login = await LoginForAsync(church, ada);

        var entry = Single((await HomeAsync(church, login)).ToDecide!, "Test Standing");
        var chooser = await Call(church, login).GetRequiredService<Abstractions.CareList.IGetCareListTeamsService>().GetAsync();

        Assert.Equal(2, entry.Count);
        Assert.Contains(entry.Rows, r => r.NeedId == need);
        Assert.Equal(entry.Count, chooser.YourTeams.Single(t => t.Name == "Test Standing").NoOneGoingCount);
    }

    [Fact]
    public async Task An_Assignment_made_long_ago_keeps_its_row_out_of_No_one_going_and_no_passing_of_time_ends_it()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var team = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada);
        var rule = await AddRuleAsync(church, "Monthly visit", team);
        var person = await church.AddPersonAsync("Olga", "Overdale");
        await AssignAsync(church, ada, rule, personId: person, madeDaysAgo: 300);
        var login = await LoginForAsync(church, ada);

        var before = Single((await HomeAsync(church, login)).ToDecide!, "Test Committee");
        Clock.Advance(TimeSpan.FromDays(120));
        var after = Single((await HomeAsync(church, login)).ToDecide!, "Test Committee");

        Assert.Equal(0, before.Count);
        Assert.Equal(0, after.Count);
    }

    [Fact]
    public async Task A_Coordinator_of_one_Team_still_gets_the_church_wide_Circumstances_up_for_review_and_Uncovered_Persons()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        await church.AddTeamAsync("Test Committee", TeamType.Committee, ada);
        var patient = await church.AddPersonAsync("Pat", "Patient", status: "Regular attender");
        await AddReviewCircumstanceAsync(church, patient, "In hospital", reviewInDays: -3);
        var child = await church.AddPersonAsync("Cam", "Childress", status: "Child");
        await OpenFieldToViewerAsync(church, BuiltInField.Circumstance);

        var decide = (await HomeAsync(church, await LoginForAsync(church, ada))).ToDecide!;

        var review = Assert.Single(decide.Review);
        Assert.Equal(("Pat Patient", "In hospital", -3), (review.PersonName, review.Circumstance!.Label, review.DaysUntilReview));
        Assert.Equal(Today.AddDays(-3), review.ReviewDate);
        Assert.Equal(patient, review.PersonId);
        Assert.Contains(decide.Uncovered, u => u.PersonName == "Cam Childress" && u.MembershipStatus == "Child" && u.PersonId == child);
        Assert.DoesNotContain(decide.Uncovered, u => u.PersonName == "Pat Patient"); // the hospital Circumstance brings a default Rule to cover them
    }

    [Fact]
    public async Task With_the_default_lead_time_a_Circumstance_is_up_for_review_7_days_before_its_date_and_not_8_and_a_changed_Fine_tuning_value_applies_on_the_next_read()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        await church.AddTeamAsync("Test Committee", TeamType.Committee, ada);
        var seven = await church.AddPersonAsync("Sev", "Seven", status: "Inactive");
        var eight = await church.AddPersonAsync("Ate", "Eight", status: "Inactive");
        await AddReviewCircumstanceAsync(church, seven, "In hospital", reviewInDays: 7);
        await AddReviewCircumstanceAsync(church, eight, "In hospital", reviewInDays: 8);

        var byDefault = (await HomeAsAdminAsync(church)).ToDecide!.Review.Select(r => r.PersonName);
        await SetFineTuningAsync(church, FineTuningValues.Defaults with { CircumstanceReviewLeadDays = 14 });
        var earlier = (await HomeAsAdminAsync(church)).ToDecide!.Review.Select(r => r.PersonName);

        Assert.Equal(["Sev Seven"], byDefault);
        Assert.Equal(["Sev Seven", "Ate Eight"], earlier);
    }

    [Fact]
    public async Task An_Admin_gets_the_Import_part_with_the_flagged_Persons_and_the_stale_flag_exactly_when_the_age_exceeds_the_reminder_age()
    {
        var church = await NewChurchAsync();
        var gone = await church.AddPersonAsync("Gwen", "Gonaway", status: "Inactive");
        var moved = await church.AddPersonAsync("Moe", "Movedon", status: "Inactive");
        await ImportAsync(church, daysAgo: 60, (moved, "Not in the earlier export"));
        await ImportAsync(church, daysAgo: 30, (gone, "No longer in the Source system"));

        var onTheDay = (await HomeAsAdminAsync(church)).ToDecide!.Import!;
        Clock.Advance(TimeSpan.FromDays(1));
        var pastIt = (await HomeAsAdminAsync(church)).ToDecide!.Import!;

        Assert.Equal(("Gwen Gonaway", "No longer in the Source system"), Assert.Single(onTheDay.Flagged) is var f ? (f.PersonName, f.Description) : default);
        Assert.Equal(Today.AddDays(-30), onTheDay.LastImportOn);
        Assert.Equal((30, 30, false), (onTheDay.DaysSinceLastImport, onTheDay.ReminderDays, onTheDay.IsPastReminder));
        Assert.Equal((31, true), (pastIt.DaysSinceLastImport, pastIt.IsPastReminder));
    }

    [Fact]
    public async Task With_no_Import_yet_an_Admin_is_told_it_is_time_for_one()
    {
        var church = await NewChurchAsync();

        var import = (await HomeAsAdminAsync(church)).ToDecide!.Import!;

        Assert.Null(import.LastImportOn);
        Assert.Null(import.DaysSinceLastImport);
        Assert.True(import.IsPastReminder);
        Assert.Empty(import.Flagged);
    }

    private static Abstractions.Home.HomeTeamWaiting Single(Abstractions.Home.HomeToDecide decide, string team) =>
        decide.Teams.Single(t => t.Team.Name == team);
}
