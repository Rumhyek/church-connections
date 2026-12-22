using ChurchConnections.Abstractions.Insights;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Insights;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.CareList;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Insights;

/// <summary>
/// The base for tests of Insights: the real Services from the host's registrations over the test's database, called as a
/// chosen Login, with helpers that lay down Connections with Mood. Everything is invented.
/// </summary>
public abstract class InsightsTest : CareListTest
{
    private readonly List<ServiceProvider> insightsProviders = [];

    /// <summary>One Connection to lay down: who made it, how long ago, and the two faces.</summary>
    /// <param name="Caregiver">The Caregiver.</param>
    /// <param name="DaysAgo">How many days before today it happened.</param>
    /// <param name="Arrival">The Arrival face, or <see langword="null"/>.</param>
    /// <param name="Departure">The Departure face, or <see langword="null"/>.</param>
    protected sealed record Visit(int Caregiver, int DaysAgo, int? Arrival = 3, int? Departure = 4);

    /// <summary>Makes a scope for a Login, with the Insights Services registered.</summary>
    protected IServiceProvider OpenInsights(TestChurch church, int? loginId)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IGetCurrentChurchAndLoginProcessor>(new FixedChurchAndLoginProcessor(church.Id, loginId));
        services.AddChurchConnectionsDomain(Database.ConnectionString);
        services.AddSingleton<ISendEmailProcessor>(Email);
        services.AddChurchConnectionsAccess();
        services.AddChurchConnectionsInsights();
        var provider = services.BuildServiceProvider();
        insightsProviders.Add(provider);
        return provider.CreateScope().ServiceProvider;
    }

    /// <summary>Reads the Insights of a Rule as the church's Admin.</summary>
    protected Task<RuleInsights?> InsightsAsAdminAsync(TestChurch church, int ruleId) =>
        OpenInsights(church, church.AdminLoginId).GetRequiredService<IGetRuleInsightsService>().GetAsync(ruleId);

    /// <summary>Makes a church with a Committee Team whose Caregivers are Persons who no Rule covers.</summary>
    protected async Task<(TestChurch Church, int Team, int[] Caregivers)> ChurchWithCaregiversAsync(int caregiverCount = 4)
    {
        var church = await NewChurchAsync();
        var caregivers = new List<int>();
        for (var i = 0; i < caregiverCount; i++)
        {
            caregivers.Add(await church.AddPersonAsync($"Giver{i}", "Carewell", status: "Inactive"));
        }

        var team = await church.AddTeamAsync("Test Committee", TeamType.Committee, caregivers.ToArray());
        return (church, team, caregivers.ToArray());
    }

    /// <summary>
    /// Adds completed Connections, with Mood, to one Person (or to several together) in one save. A Connection is a Visit
    /// with the We Care Reason unless <paramref name="kind"/> or <paramref name="reason"/> say otherwise.
    /// </summary>
    protected static async Task AddVisitsAsync(
        TestChurch church, int teamId, int[] visiteeIds, IEnumerable<Visit> visits,
        Outcome outcome = Outcome.Completed, string kind = "Visit", string reason = "We Care")
    {
        var kindId = await church.KindIdAsync(kind);
        var reasonId = await church.ReasonIdAsync(reason);
        await using var context = church.Context();
        foreach (var visit in visits)
        {
            var date = Today.AddDays(-visit.DaysAgo);
            context.Connections.Add(new Connection
            {
                Date = date, CaregiverId = visit.Caregiver, KindId = kindId, ReasonId = reasonId, Outcome = outcome, TeamId = teamId,
                ArrivalFace = visit.Arrival, DepartureFace = visit.Departure,
                LoggedByLoginId = church.AdminLoginId, LoggedAt = new DateTimeOffset(date.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero),
                Visitees = visiteeIds.Select(id => new ConnectionVisitee { PersonId = id }).ToList(),
            });
        }

        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Adds <paramref name="count"/> Connections with Mood to a Person, all by one Caregiver, a month apart, the latest a
    /// day ago, so each is made on time under a 30-day Rule and each is judged "same Caregiver".
    /// </summary>
    protected static Task AddSteadySeriesAsync(TestChurch church, int teamId, int personId, int caregiverId, int count, int arrival = 3, int departure = 4, int startDaysAgo = 1) =>
        AddVisitsAsync(church, teamId, [personId], Enumerable.Range(0, count).Select(i => new Visit(caregiverId, startDaysAgo + (i * 30), arrival, departure)));

    /// <summary>Changes the church's Fine tuning, as an Admin would in Settings.</summary>
    protected static async Task SetFineTuningAsync(TestChurch church, FineTuningValues values)
    {
        await using var context = church.Context();
        var row = await context.Churches.SingleAsync(c => c.Id == church.Id);
        row.FineTuning = values;
        await context.SaveChangesAsync();
    }

    /// <summary>Saves a monthly count for a Rule, as the job would.</summary>
    protected static async Task SaveCoverageAsync(TestChurch church, int ruleId, DateOnly month, int covered, int current)
    {
        await using var context = church.Context();
        context.RuleCoverageCounts.Add(new RuleCoverageCount { RuleId = ruleId, Month = month, CoveredCount = covered, CurrentCount = current });
        await context.SaveChangesAsync();
    }

    /// <summary>Saves a monthly church-wide Uncovered count, as the job would.</summary>
    protected static async Task SaveUncoveredAsync(TestChurch church, DateOnly month, int count)
    {
        await using var context = church.Context();
        context.UncoveredCounts.Add(new UncoveredCount { Month = month, Count = count });
        await context.SaveChangesAsync();
    }

    /// <inheritdoc />
    public override async Task DisposeAsync()
    {
        foreach (var provider in insightsProviders)
        {
            await provider.DisposeAsync();
        }

        await base.DisposeAsync();
    }
}
