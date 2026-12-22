using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Home;

/// <summary>Needs on Home: whose they are, when they close, and when they come back.</summary>
public class HomeNeedsTests : HomeTest
{
    [Fact]
    public async Task An_open_Need_of_a_Standing_Team_is_among_the_Needs_of_the_Caregiver_holding_the_Standing_assignment_for_that_Persons_Household_and_of_no_other()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var ben = await church.AddPersonAsync("Ben", "Yarrowby", status: "Inactive");
        var cleo = await church.AddPersonAsync("Cleo", "Zimmern", status: "Inactive");
        var standing = await church.AddTeamAsync("Test Standing", TeamType.Standing, ada, ben, cleo);
        var quill = await church.AddHouseholdAsync("Quill");
        var hal = await church.AddPersonAsync("Hal", "Quill", quill);
        await StandingAsync(church, standing, ben, quill);
        var need = await AddNeedAsync(church, hal, standing, "Had a fall at home; asked for a call", daysAgo: 5);

        var bens = (await HomeAsync(church, await LoginForAsync(church, ben))).ToSee!;
        var cleos = (await HomeAsync(church, await LoginForAsync(church, cleo))).ToSee!;
        var adas = (await HomeAsync(church, await LoginForAsync(church, ada))).ToSee!;

        var row = Assert.Single(bens.Needs.Rows);
        Assert.Equal(1, bens.NeedCount);
        Assert.True(row.IsNeed);
        Assert.Equal(need, row.NeedId);
        Assert.Equal("Had a fall at home; asked for a call", row.NeedText);
        Assert.Equal(5, row.DaysSinceRaised);
        Assert.Equal("Hal Quill", row.Name);
        Assert.Equal(hal, row.PersonId);
        Assert.True(row.IsStandingAssignment);
        Assert.Null(row.State);
        Assert.Equal(0, cleos.NeedCount);
        Assert.Equal(0, adas.NeedCount);
    }

    [Fact]
    public async Task A_Need_stays_open_after_a_Connection_is_logged_some_other_way_or_attempted_from_it_closes_after_a_completed_one_and_returns_when_that_is_changed_or_removed()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var team = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada);
        var person = await church.AddPersonAsync("Dina", "Overdale");
        var need = await AddNeedAsync(church, person, team, "Needs a lift to church");
        await AssignAsync(church, ada, needId: need);
        var login = await LoginForAsync(church, ada);

        async Task<int> NeedsAsync() => (await HomeAsync(church, login)).ToSee!.NeedCount;

        Assert.Equal(1, await NeedsAsync());

        await AddConnectionAsync(church, ada, team, Today.AddDays(-1), Outcome.Completed, [person]);
        Assert.Equal(1, await NeedsAsync());

        await AddConnectionAsync(church, ada, team, Today, Outcome.Attempted, [person], needId: need);
        await AddConnectionAsync(church, ada, team, Today, Outcome.Declined, [person], needId: need);
        Assert.Equal(1, await NeedsAsync());

        var closing = await AddConnectionAsync(church, ada, team, Today, Outcome.Completed, [person], needId: need);
        Assert.Equal(0, await NeedsAsync());

        await SetConnectionAsync(church, closing, c => c.Outcome = Outcome.Attempted);
        Assert.Equal(1, await NeedsAsync());

        await SetConnectionAsync(church, closing, c => c.Outcome = Outcome.Completed);
        Assert.Equal(0, await NeedsAsync());

        await SetConnectionAsync(church, closing, c => c.IsDeleted = true);
        Assert.Equal(1, await NeedsAsync());
    }

    private static async Task SetConnectionAsync(Data.TestChurch church, int connectionId, Action<Domain.LogConnection.Connection> change)
    {
        await using var context = church.Context();
        var connection = await context.Connections.SingleAsync(c => c.Id == connectionId);
        change(connection);
        await context.SaveChangesAsync();
    }
}
