using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Access;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.CareList;

/// <summary>
/// The base for tests of the Care list Services: the real Services from the host's registrations over the test's
/// database, called as a chosen Login. Everything is invented.
/// </summary>
public abstract class CareListTest : AccessTest
{
    /// <summary>The day the clock stands on.</summary>
    protected static readonly DateOnly Today = new(2026, 12, 20);

    private readonly List<ServiceProvider> careProviders = [];

    /// <summary>Makes a scope for a Login, with the Care list Services registered.</summary>
    protected IServiceProvider Call(TestChurch church, int loginId)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IGetCurrentChurchAndLoginProcessor>(new FixedChurchAndLoginProcessor(church.Id, loginId));
        services.AddChurchConnectionsDomain(Database.ConnectionString);
        services.AddSingleton<ISendEmailProcessor>(Email);
        services.AddChurchConnectionsAccess();
        services.AddChurchConnectionsCareList();
        var provider = services.BuildServiceProvider();
        careProviders.Add(provider);
        return provider.CreateScope().ServiceProvider;
    }

    /// <summary>
    /// Adds a Rule that covers Members, accepts the Visit Kind, and took effect long enough ago to be judged. Caregivers
    /// in these tests have the Inactive status, so no Rule covers them.
    /// </summary>
    protected static async Task<int> AddRuleAsync(
        TestChurch church, string name, int teamId, Unit unit = Unit.Person, int intervalDays = 30, Continuity continuity = Continuity.Any, DateOnly? tookEffectOn = null,
        string coveredStatus = "Member")
    {
        var visit = await church.KindIdAsync("Visit");
        var member = await church.MembershipStatusIdAsync(coveredStatus);
        await using var context = church.Context();
        var rule = new Rule
        {
            Name = name, TeamId = teamId, Unit = unit, Continuity = continuity, IntervalDays = intervalDays,
            TookEffectOn = tookEffectOn ?? Today.AddDays(-400),
            AcceptedKinds = [new RuleAcceptedKind { KindId = visit }],
            CoveredMembershipStatuses = [new RuleCoveredMembershipStatus { MembershipStatusId = member }],
        };
        context.Rules.Add(rule);
        await context.SaveChangesAsync();
        return rule.Id;
    }

    /// <summary>Adds a Connection with any Outcome by a Caregiver for a Team, with the Visit Kind and the We Care Reason.</summary>
    protected static async Task<int> AddConnectionAsync(
        TestChurch church, int caregiverId, int teamId, DateOnly date, Outcome outcome, int[] visiteeIds, int? needId = null, string kind = "Visit")
    {
        var kindId = await church.KindIdAsync(kind);
        var reasonId = await church.ReasonIdAsync("We Care");
        await using var context = church.Context();
        var connection = new Connection
        {
            Date = date, CaregiverId = caregiverId, KindId = kindId, ReasonId = reasonId, Outcome = outcome, TeamId = teamId, NeedId = needId,
            LoggedByLoginId = church.AdminLoginId, LoggedAt = new DateTimeOffset(date.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero),
            Visitees = visiteeIds.Select(id => new ConnectionVisitee { PersonId = id }).ToList(),
        };
        context.Connections.Add(connection);
        await context.SaveChangesAsync();
        return connection.Id;
    }

    /// <summary>Starts a Circumstance of a named type for a Person, in force since a number of days ago.</summary>
    protected static async Task AddCircumstanceAsync(TestChurch church, int personId, string typeName, int sinceDaysAgo = 100)
    {
        var typeId = await church.CircumstanceTypeIdAsync(typeName);
        await using var context = church.Context();
        context.Circumstances.Add(new Circumstance { PersonId = personId, CircumstanceTypeId = typeId, StartDate = Today.AddDays(-sinceDaysAgo) });
        await context.SaveChangesAsync();
    }

    /// <summary>Lets the Viewer Role see a built-in field, as an Admin would in Settings.</summary>
    protected static async Task OpenFieldToViewerAsync(TestChurch church, BuiltInField field)
    {
        await using var context = church.Context();
        var viewerId = await context.Roles.Where(r => r.Name == "Viewer").Select(r => r.Id).SingleAsync();
        var privacy = await context.FieldPrivacies.SingleAsync(f => f.BuiltInField == field);
        context.FieldPrivacyRoles.Add(new FieldPrivacyRole { FieldPrivacyId = privacy.Id, RoleId = viewerId });
        await context.SaveChangesAsync();
    }

    /// <summary>Raises an open Need for a Person on a Team.</summary>
    protected static async Task<int> AddNeedAsync(TestChurch church, int personId, int teamId, string text, int daysAgo = 3, string reason = "Need")
    {
        var reasonId = await church.ReasonIdAsync(reason);
        await using var context = church.Context();
        var need = new Need { PersonId = personId, TeamId = teamId, ReasonId = reasonId, Text = text, RaisedOn = Today.AddDays(-daysAgo), RaisedByLoginId = church.AdminLoginId };
        context.Needs.Add(need);
        await context.SaveChangesAsync();
        return need.Id;
    }

    /// <summary>Makes a scope for the church's Admin.</summary>
    protected IServiceProvider CallAsAdmin(TestChurch church) => Call(church, church.AdminLoginId);

    /// <inheritdoc />
    public override async Task DisposeAsync()
    {
        foreach (var provider in careProviders)
        {
            await provider.DisposeAsync();
        }

        await base.DisposeAsync();
    }
}
