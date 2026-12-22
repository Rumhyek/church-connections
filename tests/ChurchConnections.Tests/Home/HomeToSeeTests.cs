using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Tests.Home;

/// <summary>The "To see" part of Home: the user's own Needs, Overdue, Due soon and Current rows across every Team.</summary>
public class HomeToSeeTests : HomeTest
{
    [Fact]
    public async Task Counts_add_up_across_a_Committee_Team_and_a_Standing_Team_and_each_row_says_which_it_is()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var ben = await church.AddPersonAsync("Ben", "Yarrowby", status: "Inactive");
        var committee = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada, ben);
        var standing = await church.AddTeamAsync("Test Standing", TeamType.Standing, ada, ben);
        var monthly = await AddRuleAsync(church, "Monthly visit", committee);
        var yearly = await AddRuleAsync(church, "Household visit", standing, Unit.Household, coveredStatus: "Regular attender");

        var overdue = await church.AddPersonAsync("Dina", "Overdale");
        var dueSoon = await church.AddPersonAsync("Eli", "Duesby");
        var current = await church.AddPersonAsync("Fay", "Currant");
        var notMine = await church.AddPersonAsync("Gus", "Elsewhere");
        await church.AddConnectionAsync(ada, committee, Today.AddDays(-40), overdue);
        await church.AddConnectionAsync(ada, committee, Today.AddDays(-25), dueSoon);
        await church.AddConnectionAsync(ada, committee, Today.AddDays(-5), current);
        await church.AddConnectionAsync(ada, committee, Today.AddDays(-40), notMine);
        await AssignAsync(church, ben, monthly, personId: overdue);
        await AssignAsync(church, ben, monthly, personId: dueSoon);
        await AssignAsync(church, ben, monthly, personId: current);
        await AssignAsync(church, ada, monthly, personId: notMine);

        var quill = await church.AddHouseholdAsync("Quill");
        var quillAdult = await church.AddPersonAsync("Hal", "Quill", quill, "Regular attender");
        await church.AddPersonAsync("Ivy", "Quill", quill, "Regular attender");
        await church.AddConnectionAsync(ada, standing, Today.AddDays(-45), quillAdult);
        await StandingAsync(church, standing, ben, quill);

        var home = await HomeAsync(church, await LoginForAsync(church, ben));
        var see = home.ToSee!;

        Assert.Equal((0, 2, 1, 1), (see.NeedCount, see.OverdueCount, see.DueSoonCount, see.CurrentCount));
        Assert.Equal(2, see.Overdue.Total);
        var household = see.Overdue.Rows.Single(r => r.IsHousehold);
        Assert.Equal("The Quill household", household.Name);
        Assert.True(household.IsStandingAssignment);
        Assert.False(household.IsAssignment);
        Assert.Equal(quill, household.SubjectId);
        Assert.Equal(quillAdult, household.PersonId);
        Assert.Equal(TeamType.Standing, household.Team.Type);
        Assert.Equal(yearly, household.RuleId);
        Assert.Equal("Household visit", household.RuleName);
        var person = see.Overdue.Rows.Single(r => !r.IsHousehold);
        Assert.False(person.IsStandingAssignment);
        Assert.True(person.IsAssignment);
        Assert.Equal("Dina Overdale", person.Name);
        Assert.Equal("Test Committee", person.Team.Name);
        Assert.Equal(-10, person.DaysUntilDue);
        Assert.Equal(CareState.Overdue, person.State);
        Assert.Equal(["Test Committee", "Test Standing"], see.Teams.Select(t => t.Name).Order());
    }

    [Fact]
    public async Task Rows_inside_Overdue_come_in_order_of_Lateness_so_a_short_Interval_a_little_late_goes_before_a_long_one_the_same_days_late()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var team = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada);
        var monthly = await AddRuleAsync(church, "Monthly visit", team, intervalDays: 30);
        var weekly = await AddRuleAsync(church, "Weekly visit", team, intervalDays: 7, coveredStatus: "Regular attender");
        var monthlyPerson = await church.AddPersonAsync("Mona", "Monthly");
        var weeklyPerson = await church.AddPersonAsync("Wes", "Weekly", status: "Regular attender");
        await church.AddConnectionAsync(ada, team, Today.AddDays(-44), monthlyPerson);   // 14 days late of 30
        await church.AddConnectionAsync(ada, team, Today.AddDays(-21), weeklyPerson);    // 14 days late of 7
        await AssignAsync(church, ada, monthly, personId: monthlyPerson);
        await AssignAsync(church, ada, weekly, personId: weeklyPerson);

        var home = await HomeAsync(church, await LoginForAsync(church, ada));

        Assert.Equal(["Wes Weekly", "Mona Monthly"], home.ToSee!.Overdue.Rows.Select(r => r.Name));
    }

    [Fact]
    public async Task A_group_longer_than_the_limit_returns_the_limit_the_total_and_the_leftover_count_per_Team()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var first = await church.AddTeamAsync("Test First", TeamType.Committee, ada);
        var second = await church.AddTeamAsync("Test Second", TeamType.Committee, ada);
        var firstRule = await AddRuleAsync(church, "First visit", first);
        var secondRule = await AddRuleAsync(church, "Second visit", second, coveredStatus: "Child");
        for (var i = 0; i < 6; i++)
        {
            var person = await church.AddPersonAsync($"Fran{i}", "Firstly");
            await church.AddConnectionAsync(ada, first, Today.AddDays(-40 - i), person);
            await AssignAsync(church, ada, firstRule, personId: person);
        }

        for (var i = 0; i < 2; i++)
        {
            var person = await church.AddPersonAsync($"Sol{i}", "Secondly", status: "Child");
            await church.AddConnectionAsync(ada, second, Today.AddDays(-100), person);
            await AssignAsync(church, ada, secondRule, personId: person);
        }

        var home = await HomeAsync(church, await LoginForAsync(church, ada));
        var overdue = home.ToSee!.Overdue;

        Assert.Equal(8, overdue.Total);
        Assert.Equal(8, home.ToSee.OverdueCount);
        Assert.Equal(5, overdue.Rows.Count);
        Assert.Equal(["Test Second", "Test Second", "Test First", "Test First", "Test First"], overdue.Rows.Select(r => r.Team.Name));
        var more = Assert.Single(overdue.More);
        Assert.Equal(("Test First", 3), (more.Team.Name, more.Hidden));
    }

    [Fact]
    public async Task Logging_a_completed_Connection_moves_a_row_out_of_Overdue_and_into_Current_on_the_next_read()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var team = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada);
        var rule = await AddRuleAsync(church, "Monthly visit", team);
        var person = await church.AddPersonAsync("Dina", "Overdale");
        await church.AddConnectionAsync(ada, team, Today.AddDays(-40), person);
        await AssignAsync(church, ada, rule, personId: person);
        var login = await LoginForAsync(church, ada);

        var before = (await HomeAsync(church, login)).ToSee!;
        await church.AddConnectionAsync(ada, team, Today, person);
        var after = (await HomeAsync(church, login)).ToSee!;

        Assert.Equal((1, 0), (before.OverdueCount, before.CurrentCount));
        Assert.Equal((0, 1), (after.OverdueCount, after.CurrentCount));
        Assert.Empty(after.Overdue.Rows);
    }

    [Fact]
    public async Task Current_leads_to_the_first_Standing_Team_the_user_is_on_and_otherwise_their_first_Team()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var ben = await church.AddPersonAsync("Ben", "Yarrowby", status: "Inactive");
        var committee = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada, ben);
        var standing = await church.AddTeamAsync("Test Standing", TeamType.Standing, ada, ben);
        var onlyCommittee = await church.AddPersonAsync("Cy", "Onlyone", status: "Inactive");
        var other = await church.AddTeamAsync("Test Other", TeamType.Committee, ada, onlyCommittee);

        var both = (await HomeAsync(church, await LoginForAsync(church, ben))).ToSee!;
        var committeeOnly = (await HomeAsync(church, await LoginForAsync(church, onlyCommittee))).ToSee!;

        Assert.Equal(standing, both.CurrentLeadsToTeamId);
        Assert.Equal(other, committeeOnly.CurrentLeadsToTeamId);
        Assert.Equal(committee, both.Teams.Single(t => t.Type == TeamType.Committee).TeamId);
    }
}
