using ChurchConnections.Abstractions.Households;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Households;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using ChurchConnections.Tests.MyVisits;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Households;

/// <summary>
/// The base for tests of the Households page's Services: the real Services from the host's registrations over the test's
/// database, called as a chosen Login. It reuses the My visits scene: a Standing Team "Test Elders" of Ada (its
/// Coordinator, with a Viewer Login), Ben and Cara, a Login for someone on no Team, and the Coordinator of another
/// Standing Team. Everything is invented.
/// </summary>
public abstract class HouseholdsTest : MyVisitsTest
{
    private readonly List<ServiceProvider> householdsProviders = [];

    /// <summary>Makes a scope for a Login with the Households Services registered, as the host does.</summary>
    protected IServiceProvider Households(TestChurch church, int? loginId)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IGetCurrentChurchAndLoginProcessor>(new FixedChurchAndLoginProcessor(church.Id, loginId));
        services.AddChurchConnectionsDomain(Database.ConnectionString);
        services.AddChurchConnectionsAccess();
        services.AddChurchConnectionsSettings();
        services.AddChurchConnectionsHouseholds();
        var provider = services.BuildServiceProvider();
        householdsProviders.Add(provider);
        return provider.CreateScope().ServiceProvider;
    }

    /// <summary>Gets the Households page of the scene's Team as a Login.</summary>
    protected Task<StandingAssignments> ReadAsync(Scene scene, int loginId) =>
        Households(scene.Church, loginId).GetRequiredService<IGetStandingAssignmentsService>().GetAsync(scene.Team);

    /// <summary>Gets the Households page as the Team's Coordinator.</summary>
    protected Task<StandingAssignments> ReadAsCoordinatorAsync(Scene scene) => ReadAsync(scene, scene.AdaLogin);

    /// <summary>Applies changes to the scene's Team as its Coordinator.</summary>
    protected Task<StandingChangeResult> ChangeAsync(Scene scene, params StandingChange[] changes) =>
        Households(scene.Church, scene.AdaLogin).GetRequiredService<IChangeStandingAssignmentsService>().ChangeAsync(scene.Team, changes);

    /// <summary>Gets a proposal from the scene's Team as its Coordinator.</summary>
    protected IProposeStandingAssignmentsService Propose(Scene scene) =>
        Households(scene.Church, scene.AdaLogin).GetRequiredService<IProposeStandingAssignmentsService>();

    /// <summary>Gives a Team Households each covered by a Rule, and returns them. The Household names are "Hh01", "Hh02" and so on, so their order is plain.</summary>
    protected static async Task<int[]> AddHouseholdsAsync(TestChurch church, int count, string prefix = "Hh")
    {
        var ids = new List<int>();
        for (var i = 1; i <= count; i++)
        {
            ids.Add((await AddHouseholdAsync(church, $"{prefix}{i:D2}", "Pat")).Household);
        }

        return ids.ToArray();
    }

    /// <summary>The Caregiver who holds a Household on a Team in the database, or <see langword="null"/>: what the page reads, read directly so a test can check the stored rows.</summary>
    protected static async Task<int?> HolderAsync(TestChurch church, int teamId, int householdId)
    {
        await using var context = church.Context();
        return await context.StandingAssignments
            .Where(s => s.TeamId == teamId && s.HouseholdId == householdId)
            .Select(s => (int?)s.CaregiverId)
            .SingleOrDefaultAsync();
    }

    /// <inheritdoc />
    public override async Task DisposeAsync()
    {
        foreach (var provider in householdsProviders)
        {
            await provider.DisposeAsync();
        }

        await base.DisposeAsync();
    }
}
