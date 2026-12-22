using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Timelines;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Domain.Timelines;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Timelines;

/// <summary>
/// The base for tests of the Timelines Services. It builds the real Services from the registrations the host uses, over
/// the test's database, for a chosen Login, and adds the few rows a scenario needs through the real context. The church
/// is the default one from <see cref="DatabaseTest.NewChurchAsync"/>: the Teams Elders (Standing), We Care Committee
/// (Committee) and Pastor (Standing), and four Rules, one of which covers a home bound Person for the Committee.
/// </summary>
public abstract class TimelinesTest : DatabaseTest
{
    private readonly List<ServiceProvider> providers = [];

    /// <summary>The day the clock starts on.</summary>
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
        services.AddChurchConnectionsTimelines();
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
    protected async Task<int> AddCircumstanceAsync(TestChurch church, int personId, string typeName, DateOnly? start = null, DateOnly? end = null)
    {
        var typeId = await church.CircumstanceTypeIdAsync(typeName);
        await using var context = church.Context();
        var circumstance = new Circumstance { PersonId = personId, CircumstanceTypeId = typeId, StartDate = start ?? Today, EndDate = end };
        context.Circumstances.Add(circumstance);
        await context.SaveChangesAsync();
        return circumstance.Id;
    }

    /// <summary>Adds an open Need directly.</summary>
    protected async Task AddNeedAsync(TestChurch church, int personId, string teamName)
    {
        var teamId = await church.TeamIdAsync(teamName);
        var reasonId = await church.ReasonIdAsync("Need");
        await using var context = church.Context();
        context.Needs.Add(new Need { PersonId = personId, TeamId = teamId, ReasonId = reasonId, Text = "A visit", RaisedOn = Today, RaisedByLoginId = church.AdminLoginId });
        await context.SaveChangesAsync();
    }

    /// <summary>Adds a Standing assignment on a Team: a Caregiver paired with a Household, or a single Person.</summary>
    protected async Task AddStandingAsync(TestChurch church, string teamName, int caregiverId, int? householdId = null, int? personId = null)
    {
        var teamId = await church.TeamIdAsync(teamName);
        await using var context = church.Context();
        context.StandingAssignments.Add(new StandingAssignment { TeamId = teamId, CaregiverId = caregiverId, HouseholdId = householdId, PersonId = personId, BeganOn = Today });
        await context.SaveChangesAsync();
    }

    /// <summary>Adds a Kind the church has chosen a picture and color for.</summary>
    protected async Task AddKindAsync(TestChurch church, string name, KindPicture picture, KindColor color)
    {
        await using var context = church.Context();
        context.Kinds.Add(new Kind { Name = name, Picture = picture, Color = color, SortOrder = 50 });
        await context.SaveChangesAsync();
    }

    /// <summary>Adds a Connection with every option a scenario may need.</summary>
    protected async Task<int> AddConnectionAsync(
        TestChurch church, int caregiverId, string teamName, DateOnly date, int[] visitees, string reason = "We Care",
        Outcome outcome = Outcome.Completed, int? arrival = null, int? departure = null, string kind = "Visit",
        string? note = null, bool enteredByCaregiver = true)
    {
        var teamId = await church.TeamIdAsync(teamName);
        var reasonId = await church.ReasonIdAsync(reason);
        var kindId = await church.KindIdAsync(kind);
        await using var context = church.Context();
        var connection = new Connection
        {
            Date = date, CaregiverId = caregiverId, KindId = kindId, ReasonId = reasonId, Outcome = outcome, TeamId = teamId,
            ArrivalFace = arrival, DepartureFace = departure, Note = note, MoodEnteredByCaregiver = enteredByCaregiver,
            LoggedByLoginId = church.AdminLoginId, LoggedAt = Clock.GetUtcNow(),
            Visitees = visitees.Select(id => new ConnectionVisitee { PersonId = id }).ToList(),
        };
        context.Connections.Add(connection);
        await context.SaveChangesAsync();
        return connection.Id;
    }

    /// <summary>Removes a Connection the way the Remove button does: it is kept and hidden.</summary>
    protected async Task RemoveConnectionAsync(TestChurch church, int connectionId)
    {
        await using var context = church.Context();
        (await context.Connections.SingleAsync(c => c.Id == connectionId)).IsDeleted = true;
        await context.SaveChangesAsync();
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

    /// <summary>Reads a table as the scope's Login.</summary>
    protected static async Task<TimelineTable> TableAsync(IServiceProvider scope, TimelineSet set, int span = 12) =>
        await scope.GetRequiredService<IGetTimelinesService>().GetAsync(set, span) ?? throw new Xunit.Sdk.XunitException("Expected a table.");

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
