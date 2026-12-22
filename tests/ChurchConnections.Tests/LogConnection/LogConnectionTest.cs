using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.LogConnection;

/// <summary>
/// The base for tests of the Log a Connection Services. It builds the real Services from the registrations the host uses,
/// over the test's database, for a chosen Login, and sets up a small invented church whose Teams, Caregivers and
/// Households the tests share. What a test checks is what the Services return and what the rules module reads afterwards.
/// </summary>
public abstract class LogConnectionTest : DatabaseTest
{
    private readonly List<ServiceProvider> providers = [];

    /// <summary>The day the Clock stands at.</summary>
    protected static DateOnly Today { get; } = new(2026, 12, 20);

    /// <summary>Makes a scope for a church's Login. Pass no Login for a request nobody signed in to.</summary>
    protected IServiceProvider As(TestChurch church, int? loginId)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IGetCurrentChurchAndLoginProcessor>(new FixedChurchAndLoginProcessor(church.Id, loginId));
        services.AddChurchConnectionsDomain(Database.ConnectionString);
        services.AddChurchConnectionsAccess();
        services.AddChurchConnectionsLogConnection();
        var provider = services.BuildServiceProvider();
        providers.Add(provider);
        return provider.CreateScope().ServiceProvider;
    }

    /// <inheritdoc />
    public override async Task DisposeAsync()
    {
        foreach (var provider in providers)
        {
            await provider.DisposeAsync();
        }

        await base.DisposeAsync();
    }

    /// <summary>Builds the shared invented church. See <see cref="LogScene"/>.</summary>
    protected async Task<LogScene> SceneAsync()
    {
        var church = await NewChurchAsync();
        var olga = await church.AddPersonAsync("Olga", "Ashdown");
        var pim = await church.AddPersonAsync("Pim", "Bramblewood");
        var quin = await church.AddPersonAsync("Quin", "Copperfield");
        var rue = await church.AddPersonAsync("Rue", "Dunmere");
        var sam = await church.AddPersonAsync("Sam", "Eastlake");
        var pellworth = await church.AddHouseholdAsync("Pellworth");
        var dorothy = await church.AddPersonAsync("Dorothy", "Pellworth", pellworth);
        var clement = await church.AddPersonAsync("Clement", "Pellworth", pellworth);
        var mabel = await church.AddPersonAsync("Mabel", "Quarry");

        var elders = await church.TeamIdAsync("Elders");
        var committee = await church.TeamIdAsync("We Care Committee");
        var pastor = await church.TeamIdAsync("Pastor");
        await AddToTeamAsync(church, elders, olga, olga, quin);
        await AddToTeamAsync(church, committee, pim, pim, quin);
        await AddToTeamAsync(church, pastor, rue, rue);

        return new LogScene
        {
            Church = church, Elders = elders, Committee = committee, Pastor = pastor,
            Olga = olga, Pim = pim, Quin = quin, Rue = rue, Sam = sam,
            Dorothy = dorothy, Clement = clement, PellworthHousehold = pellworth, Mabel = mabel,
            OlgaLogin = await AddLoginAsync(church, "olga@example.org", olga),
            PimLogin = await AddLoginAsync(church, "pim@example.org", pim),
            QuinLogin = await AddLoginAsync(church, "quin@example.org", quin),
            RueLogin = await AddLoginAsync(church, "rue@example.org", rue),
            SamLogin = await AddLoginAsync(church, "sam@example.org", sam),
        };
    }

    /// <summary>Adds a Login for a Person, with the built-in Role named.</summary>
    protected static async Task<int> AddLoginAsync(TestChurch church, string email, int? personId, string roleName = "Viewer")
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

    /// <summary>Adds a custom Role holding the permissions given, and a Login on it.</summary>
    protected static async Task<int> AddLoginOnCustomRoleAsync(TestChurch church, string email, int? personId, params Permission[] permissions)
    {
        await using var context = church.Context();
        var role = new Role { Name = "Custom " + email, Permissions = permissions.Select(p => new RolePermission { Permission = p }).ToList() };
        context.Roles.Add(role);
        await context.SaveChangesAsync();
        var login = new Login
        {
            UserName = email, NormalizedUserName = email.ToUpperInvariant(), Email = email, NormalizedEmail = email.ToUpperInvariant(),
            RoleId = role.Id, PersonId = personId, SecurityStamp = Guid.NewGuid().ToString(), LockoutEnabled = true,
        };
        context.Logins.Add(login);
        await context.SaveChangesAsync();
        return login.Id;
    }

    /// <summary>Puts Persons on an existing Team, in order, and optionally makes one its Coordinator.</summary>
    protected static async Task AddToTeamAsync(TestChurch church, int teamId, int? coordinatorId, params int[] personIds)
    {
        await using var context = church.Context();
        var team = await context.Teams.Include(t => t.Caregivers).SingleAsync(t => t.Id == teamId);
        foreach (var personId in personIds)
        {
            team.Caregivers.Add(new TeamCaregiver { PersonId = personId, Position = team.Caregivers.Count + 1 });
        }

        await context.SaveChangesAsync();
        if (coordinatorId is not null)
        {
            team.CoordinatorId = coordinatorId;
            await context.SaveChangesAsync();
        }
    }

    /// <summary>Makes a Rule take effect on a day, so a covered Person can be Overdue.</summary>
    protected static async Task SetRuleTookEffectAsync(TestChurch church, string ruleName, DateOnly day)
    {
        await using var context = church.Context();
        var rule = await context.Rules.SingleAsync(r => r.Name == ruleName);
        rule.TookEffectOn = day;
        await context.SaveChangesAsync();
    }

    /// <summary>Adds a Circumstance of a type to a Person, in force from a day.</summary>
    protected static async Task AddCircumstanceAsync(TestChurch church, int personId, string typeName, DateOnly from)
    {
        await using var context = church.Context();
        var typeId = await church.CircumstanceTypeIdAsync(typeName);
        context.Circumstances.Add(new Domain.People.Circumstance { PersonId = personId, CircumstanceTypeId = typeId, StartDate = from });
        await context.SaveChangesAsync();
    }

    /// <summary>Raises a Need for a Person on a Team and returns its identifier.</summary>
    protected static async Task<int> AddNeedAsync(TestChurch church, int personId, int teamId, string reason, DateOnly raisedOn)
    {
        var reasonId = await church.ReasonIdAsync(reason);
        await using var context = church.Context();
        var need = new Need { PersonId = personId, TeamId = teamId, ReasonId = reasonId, Text = "Asked for a visit.", RaisedOn = raisedOn, RaisedByLoginId = church.AdminLoginId };
        context.Needs.Add(need);
        await context.SaveChangesAsync();
        return need.Id;
    }

    /// <summary>Closes a Need by hand.</summary>
    protected static async Task CloseNeedByHandAsync(TestChurch church, int needId, DateOnly day)
    {
        await using var context = church.Context();
        var need = await context.Needs.SingleAsync(n => n.Id == needId);
        need.ClosedOn = day;
        need.ClosedByLoginId = church.AdminLoginId;
        await context.SaveChangesAsync();
    }

    /// <summary>Reads the church's data the way a Service does, for the rules module.</summary>
    protected async Task<LoadedCare> LoadCareAsync(TestChurch church) =>
        await As(church, church.AdminLoginId).GetRequiredService<ILoadCareSnapshotProcessor>().LoadAsync();

    /// <summary>The state of a Person or Household under a Rule, as the rules module reads it now.</summary>
    protected async Task<CareState?> StateAsync(TestChurch church, string ruleName, CareSubject subject)
    {
        var ruleId = await church.RuleIdAsync(ruleName);
        var care = await LoadCareAsync(church);
        return RuleStates.GetStates(care.Snapshot, care.FineTuning, Today)
            .Where(s => s.RuleId == ruleId && s.Subject == subject)
            .Select(s => (CareState?)s.State)
            .SingleOrDefault();
    }

    /// <summary>The Needs that are open now, as the rules module reads them.</summary>
    protected async Task<IReadOnlyList<int>> OpenNeedIdsAsync(TestChurch church)
    {
        var care = await LoadCareAsync(church);
        return CareNeeds.OpenNeeds(care.Snapshot, Today).Select(n => n.Id).ToList();
    }
}
