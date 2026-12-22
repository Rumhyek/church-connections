using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Person;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.PersonPage;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.PersonPage;

/// <summary>
/// The base for tests of the Person page's Services. It builds the real Services from the registrations the host uses,
/// over the test's database, for a chosen Login, and adds the few rows a scenario needs through the real context. The
/// church is the default one from <see cref="DatabaseTest.NewChurchAsync"/>, which already has the Teams Elders and We
/// Care Committee and four Rules, so a Member is covered by the yearly Elder visit through their Household.
/// </summary>
public abstract class PersonPageTest : DatabaseTest
{
    private readonly List<ServiceProvider> providers = [];

    /// <summary>The day the clock starts on, which is the day a new church's Rules take effect.</summary>
    protected static readonly DateOnly Today = new(2026, 12, 20);

    /// <summary>Makes a scope whose current Login is the one given.</summary>
    protected IServiceProvider As(TestChurch church, int? loginId)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IGetCurrentChurchAndLoginProcessor>(new FixedChurchAndLoginProcessor(church.Id, loginId));
        services.AddChurchConnectionsDomain(Database.ConnectionString);
        services.AddDevelopmentEmail();
        services.AddChurchConnectionsAccess();
        services.AddChurchConnectionsPersonPage();
        var provider = services.BuildServiceProvider();
        providers.Add(provider);
        return provider.CreateScope().ServiceProvider;
    }

    /// <summary>Makes a scope for the church's Admin Login.</summary>
    protected IServiceProvider AsAdmin(TestChurch church) => As(church, church.AdminLoginId);

    /// <summary>Makes a scope for a new Viewer Login linked to a Person, or to nobody.</summary>
    protected async Task<IServiceProvider> AsViewerAsync(TestChurch church, int? personId = null) =>
        As(church, await AddLoginAsync(church, $"viewer{Guid.NewGuid():N}@example.org", "Viewer", personId));

    /// <summary>Adds a Login to a church and returns its identifier.</summary>
    protected async Task<int> AddLoginAsync(TestChurch church, string email, string roleName = "Viewer", int? personId = null)
    {
        await using var context = church.Context();
        var roleId = await context.Roles.Where(r => r.Name == roleName).Select(r => r.Id).SingleAsync();
        var login = new Login
        {
            UserName = email, NormalizedUserName = email.ToUpperInvariant(), Email = email, NormalizedEmail = email.ToUpperInvariant(),
            RoleId = roleId, PersonId = personId, SecurityStamp = Guid.NewGuid().ToString(), LockoutEnabled = true,
        };
        context.Logins.Add(login);
        await context.SaveChangesAsync();
        return login.Id;
    }

    /// <summary>Makes a Person a Caregiver on one of the church's Teams, and its Coordinator when asked.</summary>
    protected async Task AddCaregiverAsync(TestChurch church, string teamName, int personId, bool coordinator = false)
    {
        await using var context = church.Context();
        var team = await context.Teams.SingleAsync(t => t.Name == teamName);
        var position = await context.TeamCaregivers.CountAsync(c => c.TeamId == team.Id) + 1;
        context.TeamCaregivers.Add(new TeamCaregiver { TeamId = team.Id, PersonId = personId, Position = position });
        await context.SaveChangesAsync();
        if (coordinator)
        {
            team.CoordinatorId = personId;
            await context.SaveChangesAsync();
        }
    }

    /// <summary>Adds a Circumstance directly, with the dates given.</summary>
    protected async Task<int> AddCircumstanceAsync(TestChurch church, int personId, string typeName, DateOnly? start = null, DateOnly? review = null, DateOnly? end = null)
    {
        var typeId = await church.CircumstanceTypeIdAsync(typeName);
        await using var context = church.Context();
        var circumstance = new Circumstance { PersonId = personId, CircumstanceTypeId = typeId, StartDate = start ?? Today, ReviewDate = review, EndDate = end };
        context.Circumstances.Add(circumstance);
        await context.SaveChangesAsync();
        return circumstance.Id;
    }

    /// <summary>Adds an open Need directly.</summary>
    protected async Task<int> AddNeedAsync(TestChurch church, int personId, string teamName, string reasonName, string text, DateOnly? raisedOn = null)
    {
        var teamId = await church.TeamIdAsync(teamName);
        var reasonId = await church.ReasonIdAsync(reasonName);
        await using var context = church.Context();
        var need = new Need { PersonId = personId, TeamId = teamId, ReasonId = reasonId, Text = text, RaisedOn = raisedOn ?? Today, RaisedByLoginId = church.AdminLoginId };
        context.Needs.Add(need);
        await context.SaveChangesAsync();
        return need.Id;
    }

    /// <summary>Adds a Connection with every option a scenario may need.</summary>
    protected async Task<int> AddConnectionAsync(
        TestChurch church, int caregiverId, string teamName, DateOnly date, int[] visitees, string reason = "We Care",
        Outcome outcome = Outcome.Completed, int? needId = null, int? arrival = null, int? departure = null, string kind = "Visit")
    {
        var teamId = await church.TeamIdAsync(teamName);
        var reasonId = await church.ReasonIdAsync(reason);
        var kindId = await church.KindIdAsync(kind);
        await using var context = church.Context();
        var connection = new Connection
        {
            Date = date, CaregiverId = caregiverId, KindId = kindId, ReasonId = reasonId, Outcome = outcome, TeamId = teamId, NeedId = needId,
            ArrivalFace = arrival, DepartureFace = departure, LoggedByLoginId = church.AdminLoginId, LoggedAt = Clock.GetUtcNow(),
            Visitees = visitees.Select(id => new ConnectionVisitee { PersonId = id }).ToList(),
        };
        context.Connections.Add(connection);
        await context.SaveChangesAsync();
        return connection.Id;
    }

    /// <summary>Opens a built-in field to the Viewer Role, as an Admin would in Settings.</summary>
    protected async Task OpenFieldToViewerAsync(TestChurch church, BuiltInField field)
    {
        await using var context = church.Context();
        var viewer = await context.Roles.SingleAsync(r => r.Name == "Viewer");
        var privacy = await context.FieldPrivacies.SingleAsync(p => p.BuiltInField == field);
        context.FieldPrivacyRoles.Add(new FieldPrivacyRole { FieldPrivacyId = privacy.Id, RoleId = viewer.Id });
        await context.SaveChangesAsync();
    }

    /// <summary>Unticks the Team Coordinator column for a built-in field, as an Admin would in Settings.</summary>
    protected async Task CloseCoordinatorColumnAsync(TestChurch church, BuiltInField field)
    {
        await using var context = church.Context();
        var privacy = await context.FieldPrivacies.SingleAsync(p => p.BuiltInField == field);
        privacy.TeamCoordinatorSees = false;
        await context.SaveChangesAsync();
    }

    /// <summary>Reads a Person's page as the scope's Login.</summary>
    protected static async Task<PersonDetail> PageAsync(IServiceProvider scope, int personId) =>
        await scope.GetRequiredService<IGetPersonService>().GetAsync(personId) ?? throw new Xunit.Sdk.XunitException("Expected a Person.");

    /// <inheritdoc />
    public override async Task DisposeAsync()
    {
        foreach (var provider in providers)
        {
            await provider.DisposeAsync();
        }

        await base.DisposeAsync();
    }
}
