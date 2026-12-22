using ChurchConnections.Abstractions.MyVisits;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.MyVisits;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.CareList;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.MyVisits;

/// <summary>
/// The base for tests of My visits. It builds the real Services from the host's registrations over the test's database
/// for a chosen Login, and a Standing Team of three Caregivers whose Logins have different Roles and positions.
/// Everything is invented.
/// </summary>
public abstract class MyVisitsTest : CareListTest
{
    private readonly List<ServiceProvider> visitProviders = [];

    /// <summary>The Team, its Caregivers in Team order, and a Login for each kind of caller.</summary>
    protected sealed record Scene(
        TestChurch Church, int Team, int Ada, int Ben, int Cara,
        int AdaLogin, int BenLogin, int CaraViewerLogin, int OutsiderLogin, int OtherCoordinatorLogin, int OtherTeam);

    /// <summary>Makes a scope for a Login with My visits and logging registered, as the host does.</summary>
    protected IServiceProvider Visits(TestChurch church, int loginId)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IGetCurrentChurchAndLoginProcessor>(new FixedChurchAndLoginProcessor(church.Id, loginId));
        services.AddChurchConnectionsDomain(Database.ConnectionString);
        services.AddChurchConnectionsAccess();
        services.AddChurchConnectionsLogConnection();
        services.AddChurchConnectionsMyVisits();
        var provider = services.BuildServiceProvider();
        visitProviders.Add(provider);
        return provider.CreateScope().ServiceProvider;
    }

    /// <summary>Gets My visits for a Team as a Login.</summary>
    protected Task<TeamVisits> GetAsync(Scene scene, int loginId, int? caregiver = null, params string[] keep) =>
        Visits(scene.Church, loginId).GetRequiredService<IGetMyVisitsService>().GetAsync(scene.Team, caregiver, keep);

    /// <summary>Gets My visits as the church's Admin.</summary>
    protected Task<TeamVisits> GetAsAdminAsync(Scene scene, int? caregiver = null) => GetAsync(scene, scene.Church.AdminLoginId, caregiver);

    /// <summary>
    /// Builds a Standing Team "Test Elders" of Ada (its Coordinator), Ben and Cara, with a Login for Ada, a Viewer Login
    /// for Cara, a Login for someone not on the Team, and one for the Coordinator of another Standing Team.
    /// </summary>
    protected async Task<Scene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var ben = await church.AddPersonAsync("Ben", "Yarrowby", status: "Inactive");
        var cara = await church.AddPersonAsync("Cara", "Zellmoor", status: "Inactive");
        var dev = await church.AddPersonAsync("Dev", "Quillham", status: "Inactive");
        var team = await church.AddTeamAsync("Test Elders", TeamType.Standing, ada, ben, cara);
        var other = await church.AddTeamAsync("Other Elders", TeamType.Standing, dev);
        return new Scene(
            church, team, ada, ben, cara,
            await AddLoginAsync(church, "ada@example.org", personId: ada),
            await AddLoginAsync(church, "ben@example.org", personId: ben),
            await AddLoginAsync(church, "cara@example.org", personId: cara),
            await AddLoginAsync(church, "outsider@example.org"),
            await AddLoginAsync(church, "dev@example.org", personId: dev),
            other);
    }

    /// <summary>Adds a Household of Members with the named first names, returning the Household and its Persons.</summary>
    protected static async Task<(int Household, int[] Persons)> AddHouseholdAsync(TestChurch church, string lastName, params string[] firstNames)
    {
        var household = await church.AddHouseholdAsync(lastName);
        var persons = new List<int>();
        foreach (var first in firstNames)
        {
            persons.Add(await church.AddPersonAsync(first, lastName, household));
        }

        return (household, persons.ToArray());
    }

    /// <summary>Gives a Caregiver a Household, or as an exception a single Person, on a Team.</summary>
    protected static async Task AddStandingAsync(TestChurch church, int teamId, int caregiverId, int? householdId = null, int? personId = null)
    {
        await using var context = church.Context();
        context.StandingAssignments.Add(new StandingAssignment { TeamId = teamId, CaregiverId = caregiverId, HouseholdId = householdId, PersonId = personId, BeganOn = Today.AddDays(-300) });
        await context.SaveChangesAsync();
    }

    /// <summary>Ends a Household's Standing assignment on a Team and gives it to another Caregiver.</summary>
    protected static async Task MoveHouseholdAsync(TestChurch church, int teamId, int householdId, int toCaregiver)
    {
        await using (var context = church.Context())
        {
            foreach (var row in await context.StandingAssignments.Where(s => s.TeamId == teamId && s.HouseholdId == householdId).ToListAsync())
            {
                row.IsDeleted = true;
            }

            await context.SaveChangesAsync();
        }

        await AddStandingAsync(church, teamId, toCaregiver, householdId);
    }

    /// <inheritdoc />
    public override async Task DisposeAsync()
    {
        foreach (var provider in visitProviders)
        {
            await provider.DisposeAsync();
        }

        await base.DisposeAsync();
    }
}
