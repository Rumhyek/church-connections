using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Import;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Access;
using ChurchConnections.Tests.CareList;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.People;

/// <summary>
/// The base for tests of the People Services: the real Services from the host's registrations over the test's database,
/// called as a chosen Login. Everything is invented.
/// </summary>
public abstract class PeopleTest : CareListTest
{
    private readonly List<ServiceProvider> peopleProviders = [];

    /// <summary>Makes a scope for a Login, with the People Services registered.</summary>
    protected IServiceProvider Open(TestChurch church, int? loginId)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IGetCurrentChurchAndLoginProcessor>(new FixedChurchAndLoginProcessor(church.Id, loginId));
        services.AddChurchConnectionsDomain(Database.ConnectionString);
        services.AddSingleton<ISendEmailProcessor>(Email);
        services.AddChurchConnectionsAccess();
        services.AddChurchConnectionsPeople();
        services.AddChurchConnectionsLogConnection();
        var provider = services.BuildServiceProvider();
        peopleProviders.Add(provider);
        return provider.CreateScope().ServiceProvider;
    }

    /// <summary>Gets the list as the church's Admin.</summary>
    protected Task<PeopleList> ListAsAdminAsync(TestChurch church, PeopleListQuery? query = null) =>
        Open(church, church.AdminLoginId).GetRequiredService<IGetPeopleListService>().GetAsync(query ?? new PeopleListQuery());

    /// <summary>Gets the list as a Login.</summary>
    protected Task<PeopleList> ListAsync(TestChurch church, int loginId, PeopleListQuery? query = null) =>
        Open(church, loginId).GetRequiredService<IGetPeopleListService>().GetAsync(query ?? new PeopleListQuery());

    /// <summary>Gets the chip counts as the church's Admin.</summary>
    protected Task<PeopleFilters> FiltersAsAdminAsync(TestChurch church, bool includeInactive = false) =>
        Open(church, church.AdminLoginId).GetRequiredService<IGetPeopleFiltersService>().GetAsync(includeInactive);

    /// <summary>Gets the chip counts as a Login.</summary>
    protected Task<PeopleFilters> FiltersAsync(TestChurch church, int loginId, bool includeInactive = false) =>
        Open(church, loginId).GetRequiredService<IGetPeopleFiltersService>().GetAsync(includeInactive);

    /// <summary>The names of the members who match, across every Household returned.</summary>
    protected static string[] MatchingNames(PeopleList list) =>
        list.Households.SelectMany(h => h.Members).Where(m => m.Matches).Select(m => m.Name).Order().ToArray();

    /// <summary>The Household names, in the order returned.</summary>
    protected static string[] HouseholdNames(PeopleList list) => list.Households.Select(h => h.Name).ToArray();

    /// <summary>Adds a Circumstance with a review date.</summary>
    protected static async Task AddReviewableCircumstanceAsync(TestChurch church, int personId, string typeName, int reviewInDays, int sinceDaysAgo = 10)
    {
        var typeId = await church.CircumstanceTypeIdAsync(typeName);
        await using var context = church.Context();
        context.Circumstances.Add(new Circumstance
        {
            PersonId = personId, CircumstanceTypeId = typeId, StartDate = Today.AddDays(-sinceDaysAgo), ReviewDate = Today.AddDays(reviewInDays),
        });
        await context.SaveChangesAsync();
    }

    /// <summary>Lets every Role see Circumstances and Sensitive items in full, as the Admin could.</summary>
    protected static async Task OpenCircumstancesToViewerAsync(TestChurch church, bool includingSensitive)
    {
        await OpenFieldToViewerAsync(church, BuiltInField.Circumstance);
        if (includingSensitive)
        {
            await OpenFieldToViewerAsync(church, BuiltInField.SensitiveItems);
        }
    }

    /// <summary>Adds a Login for the Viewer Role and returns its identifier.</summary>
    protected Task<int> AddViewerAsync(TestChurch church) => AddLoginAsync(church, "viewer@example.org");

    /// <summary>Sets a Person's Membership status.</summary>
    protected static async Task SetStatusAsync(TestChurch church, int personId, string status)
    {
        var statusId = await church.MembershipStatusIdAsync(status);
        await using var context = church.Context();
        var person = await context.Persons.SingleAsync(p => p.Id == personId);
        person.MembershipStatusId = statusId;
        await context.SaveChangesAsync();
    }

    /// <summary>Flags a Person as the last Import would.</summary>
    protected static async Task FlagAsync(TestChurch church, int personId, string description)
    {
        await using var context = church.Context();
        var sourceSystemId = await context.SourceSystems.Select(s => s.Id).SingleAsync();
        var run = new ImportRun { SourceSystemId = sourceSystemId, RanAt = DateTimeOffset.UtcNow, RanByLoginId = church.AdminLoginId };
        context.ImportRuns.Add(run);
        await context.SaveChangesAsync();
        context.ImportFlags.Add(new ImportFlag { PersonId = personId, ImportRunId = run.Id, Reason = Abstractions.Import.ImportFlagReason.NoLongerInSourceSystem, Description = description });
        await context.SaveChangesAsync();
    }

    /// <inheritdoc />
    public override async Task DisposeAsync()
    {
        foreach (var provider in peopleProviders)
        {
            await provider.DisposeAsync();
        }

        await base.DisposeAsync();
    }
}
