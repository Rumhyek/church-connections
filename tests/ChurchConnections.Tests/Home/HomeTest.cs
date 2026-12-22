using ChurchConnections.Abstractions.Home;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Home;
using ChurchConnections.Domain.Import;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.CareList;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Home;

/// <summary>
/// The base for tests of Home: the real <see cref="IGetHomeService"/> from the host's registrations over the test's
/// database, called as a chosen Login, with helpers for the Assignments, Imports and review dates Home reads. Everything
/// is invented.
/// </summary>
public abstract class HomeTest : CareListTest
{
    private readonly List<ServiceProvider> homeProviders = [];

    /// <summary>Reads Home as a Login of the church.</summary>
    protected async Task<HomeOverview> HomeAsync(TestChurch church, int loginId)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IGetCurrentChurchAndLoginProcessor>(new FixedChurchAndLoginProcessor(church.Id, loginId));
        services.AddChurchConnectionsDomain(Database.ConnectionString);
        services.AddSingleton<ISendEmailProcessor>(Email);
        services.AddChurchConnectionsAccess();
        services.AddChurchConnectionsHome();
        var provider = services.BuildServiceProvider();
        homeProviders.Add(provider);
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IGetHomeService>().GetAsync();
    }

    /// <summary>Reads Home as the church's Admin.</summary>
    protected Task<HomeOverview> HomeAsAdminAsync(TestChurch church) => HomeAsync(church, church.AdminLoginId);

    /// <summary>Makes an Assignment of a Caregiver for a row under a Rule, or for a Need.</summary>
    protected static async Task AssignAsync(
        TestChurch church, int caregiverId, int? ruleId = null, int? personId = null, int? householdId = null, int? needId = null, int madeDaysAgo = 1)
    {
        await using var context = church.Context();
        context.Assignments.Add(new Assignment
        {
            CaregiverId = caregiverId, RuleId = ruleId, PersonId = personId, HouseholdId = householdId, NeedId = needId,
            MadeOn = Today.AddDays(-madeDaysAgo), MadeByLoginId = church.AdminLoginId,
        });
        await context.SaveChangesAsync();
    }

    /// <summary>Gives a Household to a Caregiver of a Standing Team.</summary>
    protected static async Task StandingAsync(TestChurch church, int teamId, int caregiverId, int householdId)
    {
        await using var context = church.Context();
        context.StandingAssignments.Add(new StandingAssignment { TeamId = teamId, CaregiverId = caregiverId, HouseholdId = householdId, BeganOn = Today.AddDays(-200) });
        await context.SaveChangesAsync();
    }

    /// <summary>Finds the Household of a Person.</summary>
    protected static async Task<int> HouseholdOfAsync(TestChurch church, int personId)
    {
        await using var context = church.Context();
        return await context.Persons.Where(p => p.Id == personId).Select(p => p.HouseholdId).SingleAsync();
    }

    /// <summary>Records an Import that ran some days ago and flagged the given Persons.</summary>
    protected static async Task ImportAsync(TestChurch church, int daysAgo, params (int PersonId, string Description)[] flagged)
    {
        await using var context = church.Context();
        var run = new ImportRun
        {
            SourceSystemId = await context.SourceSystems.Select(s => s.Id).SingleAsync(),
            RanAt = new DateTimeOffset(Today.AddDays(-daysAgo).ToDateTime(new TimeOnly(9, 0)), TimeSpan.Zero),
            RanByLoginId = church.AdminLoginId,
        };
        run.NoLongerPresentCount = flagged.Length;
        context.ImportRuns.Add(run);
        await context.SaveChangesAsync();
        foreach (var (personId, description) in flagged)
        {
            context.ImportFlags.Add(new ImportFlag { PersonId = personId, ImportRunId = run.Id, Reason = Abstractions.Import.ImportFlagReason.NoLongerInSourceSystem, Description = description });
        }

        await context.SaveChangesAsync();
    }

    /// <summary>Starts a temporary Circumstance for a Person with a review date a number of days from today (negative for the past).</summary>
    protected static async Task AddReviewCircumstanceAsync(TestChurch church, int personId, string typeName, int reviewInDays)
    {
        var typeId = await church.CircumstanceTypeIdAsync(typeName);
        await using var context = church.Context();
        context.Circumstances.Add(new Circumstance { PersonId = personId, CircumstanceTypeId = typeId, StartDate = Today.AddDays(-40), ReviewDate = Today.AddDays(reviewInDays) });
        await context.SaveChangesAsync();
    }

    /// <summary>Changes the church's Fine tuning, as an Admin would in Settings.</summary>
    protected static async Task SetFineTuningAsync(TestChurch church, FineTuningValues values)
    {
        await using var context = church.Context();
        var row = await context.Churches.SingleAsync(c => c.Id == church.Id);
        row.FineTuning = values;
        await context.SaveChangesAsync();
    }

    /// <summary>Makes the Person's Login: a Viewer unless a Role is named.</summary>
    protected Task<int> LoginForAsync(TestChurch church, int personId, string roleName = "Viewer") =>
        AddLoginAsync(church, $"person{personId}@example.org", roleName, personId);

    /// <inheritdoc />
    public override async Task DisposeAsync()
    {
        foreach (var provider in homeProviders)
        {
            await provider.DisposeAsync();
        }

        await base.DisposeAsync();
    }
}
