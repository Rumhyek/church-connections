using ChurchConnections.Abstractions.CareSheet;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.CareSheet;
using ChurchConnections.Domain.MyVisits;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.CareList;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.CareSheet;

/// <summary>
/// The base for tests of the Care sheet Service: the real Service from the host's registrations over the test's database,
/// called as a chosen Login, with the Care list Services beside it so a test can compare the two. Everything is invented.
/// </summary>
public abstract class CareSheetTest : CareListTest
{
    private readonly List<ServiceProvider> sheetProviders = [];

    /// <summary>A Committee Team of Ada (its Coordinator), Ben and Cara, with a Login for each kind of caller.</summary>
    protected sealed record CommitteeScene(
        TestChurch Church, int Team, int Ada, int Ben, int Cara, int CoordinatorLogin, int ViewerLogin, int OtherCoordinatorLogin, int OtherTeam);

    /// <summary>A Standing Team of Ada (its Coordinator), Ben and Cara.</summary>
    protected sealed record StandingScene(TestChurch Church, int Team, int Ada, int Ben, int Cara, int CoordinatorLogin, int ViewerLogin);

    /// <summary>Makes a scope for a Login with every Service the Care sheet and its comparisons need.</summary>
    protected IServiceProvider Sheets(TestChurch church, int loginId)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IGetCurrentChurchAndLoginProcessor>(new FixedChurchAndLoginProcessor(church.Id, loginId));
        services.AddChurchConnectionsDomain(Database.ConnectionString);
        services.AddSingleton<ISendEmailProcessor>(Email);
        services.AddChurchConnectionsAccess();
        services.AddChurchConnectionsSettings();
        services.AddChurchConnectionsCareList();
        services.AddChurchConnectionsMyVisits();
        services.AddChurchConnectionsCareSheet();
        var provider = services.BuildServiceProvider();
        sheetProviders.Add(provider);
        return provider.CreateScope().ServiceProvider;
    }

    /// <summary>Gets the sheets for a Team as a Login.</summary>
    protected Task<PrintedCareSheets> GetAsync(TestChurch church, int loginId, int teamId) =>
        Sheets(church, loginId).GetRequiredService<IGetCareSheetService>().GetAsync(teamId);

    /// <summary>Gets the sheets for a Team as the church's Admin.</summary>
    protected Task<PrintedCareSheets> GetAsAdminAsync(TestChurch church, int teamId) => GetAsync(church, church.AdminLoginId, teamId);

    /// <summary>The keys of a group's entries, or none when the sheet has no such group.</summary>
    protected static string[] KeysOf(PrintedSheet sheet, PrintedGroupKind kind) =>
        sheet.Groups.SingleOrDefault(g => g.Kind == kind)?.Entries.Select(e => e.Key).ToArray() ?? [];

    /// <summary>Builds a Committee Team "Test Committee" whose Caregivers have no Rule of their own to be covered by.</summary>
    protected async Task<CommitteeScene> CommitteeSceneAsync()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var ben = await church.AddPersonAsync("Ben", "Yarrowby", status: "Inactive");
        var cara = await church.AddPersonAsync("Cara", "Zellmoor", status: "Inactive");
        var dev = await church.AddPersonAsync("Dev", "Quillham", status: "Inactive");
        var team = await church.AddTeamAsync("Test Committee", TeamType.Committee, ada, ben, cara);
        var other = await church.AddTeamAsync("Other Committee", TeamType.Committee, dev);
        return new CommitteeScene(
            church, team, ada, ben, cara,
            await AddLoginAsync(church, "ada@example.org", personId: ada),
            await AddLoginAsync(church, "viewer@example.org"),
            await AddLoginAsync(church, "dev@example.org", personId: dev),
            other);
    }

    /// <summary>Builds a Standing Team "Test Elders" of Ada (its Coordinator), Ben and Cara.</summary>
    protected async Task<StandingScene> StandingSceneAsync()
    {
        var church = await NewChurchAsync();
        var ada = await church.AddPersonAsync("Ada", "Wrenfield", status: "Inactive");
        var ben = await church.AddPersonAsync("Ben", "Yarrowby", status: "Inactive");
        var cara = await church.AddPersonAsync("Cara", "Zellmoor", status: "Inactive");
        var team = await church.AddTeamAsync("Test Elders", TeamType.Standing, ada, ben, cara);
        return new StandingScene(
            church, team, ada, ben, cara,
            await AddLoginAsync(church, "ada@example.org", personId: ada),
            await AddLoginAsync(church, "viewer@example.org"));
    }

    /// <summary>Gives a Caregiver a Household on a Standing Team.</summary>
    protected static async Task AddStandingAsync(TestChurch church, int teamId, int caregiverId, int householdId, int? personId = null)
    {
        await using var context = church.Context();
        context.StandingAssignments.Add(new StandingAssignment { TeamId = teamId, CaregiverId = caregiverId, HouseholdId = personId is null ? householdId : null, PersonId = personId, BeganOn = Today.AddDays(-300) });
        await context.SaveChangesAsync();
    }

    /// <summary>Adds a Household of Members and returns it with its Persons.</summary>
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

    /// <summary>Adds a Reason, Sensitive or not, and returns its identifier.</summary>
    protected static async Task<int> AddReasonAsync(TestChurch church, string name, bool sensitive)
    {
        await using var context = church.Context();
        var reason = new Reason { Name = name, IsSensitive = sensitive, SortOrder = 90 };
        context.Reasons.Add(reason);
        await context.SaveChangesAsync();
        return reason.Id;
    }

    /// <summary>Sets a built-in field's print flag, as an Admin would in Settings.</summary>
    protected static async Task SetMayPrintAsync(TestChurch church, BuiltInField field, bool mayPrint)
    {
        await using var context = church.Context();
        var privacy = await context.FieldPrivacies.SingleAsync(f => f.BuiltInField == field);
        privacy.MayPrint = mayPrint;
        await context.SaveChangesAsync();
    }

    /// <inheritdoc />
    public override async Task DisposeAsync()
    {
        foreach (var provider in sheetProviders)
        {
            await provider.DisposeAsync();
        }

        await base.DisposeAsync();
    }
}
