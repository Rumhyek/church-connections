using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Data;

/// <summary>
/// A small invented church in a test's database: a church created with its default configuration and one Admin Login,
/// with helpers to add the few Persons, Teams and Connections a test needs. Everything is invented.
/// </summary>
/// <remarks>
/// Made by <see cref="DatabaseTest.NewChurchAsync"/>. Tests that need only a handful of rows use this; tests that need a
/// realistic directory start from <see cref="DatabaseTemplate.InventedChurch"/> instead. The helpers write through the
/// real context, so the church scoping and audit behave as they do in production.
/// </remarks>
public sealed class TestChurch
{
    private readonly DatabaseTest test;
    private int personCounter;

    internal TestChurch(DatabaseTest test, int churchId, int adminLoginId)
    {
        this.test = test;
        Id = churchId;
        AdminLoginId = adminLoginId;
    }

    /// <summary>The church's identifier.</summary>
    public int Id { get; }

    /// <summary>The identifier of the church's Admin Login, which the context from <see cref="Context"/> records as the actor.</summary>
    public int AdminLoginId { get; }

    /// <summary>Opens a context for this church as its Admin Login.</summary>
    /// <returns>A new context the test disposes.</returns>
    public ChurchConnectionsContext Context() => test.OpenContext(Id, AdminLoginId);

    /// <summary>Finds a configured Kind by name.</summary>
    /// <param name="name">The Kind's name, for example <c>Visit</c>.</param>
    /// <returns>The Kind's identifier.</returns>
    public Task<int> KindIdAsync(string name) => ScalarAsync(context => context.Kinds.Where(k => k.Name == name).Select(k => k.Id));

    /// <summary>Finds a configured Reason by name.</summary>
    /// <param name="name">The Reason's name, for example <c>We Care</c>.</param>
    /// <returns>The Reason's identifier.</returns>
    public Task<int> ReasonIdAsync(string name) => ScalarAsync(context => context.Reasons.Where(r => r.Name == name).Select(r => r.Id));

    /// <summary>Finds a Membership status by name.</summary>
    /// <param name="name">The status's name, for example <c>Member</c>.</param>
    /// <returns>The status's identifier.</returns>
    public Task<int> MembershipStatusIdAsync(string name) => ScalarAsync(context => context.MembershipStatuses.Where(s => s.Name == name).Select(s => s.Id));

    /// <summary>Finds a Circumstance type by name.</summary>
    /// <param name="name">The type's name, for example <c>Home bound</c>.</param>
    /// <returns>The type's identifier.</returns>
    public Task<int> CircumstanceTypeIdAsync(string name) => ScalarAsync(context => context.CircumstanceTypes.Where(t => t.Name == name).Select(t => t.Id));

    /// <summary>Finds a Team by name.</summary>
    /// <param name="name">The Team's name, for example <c>Elders</c>.</param>
    /// <returns>The Team's identifier.</returns>
    public Task<int> TeamIdAsync(string name) => ScalarAsync(context => context.Teams.Where(t => t.Name == name).Select(t => t.Id));

    /// <summary>Finds a Rule by name.</summary>
    /// <param name="name">The Rule's name.</param>
    /// <returns>The Rule's identifier.</returns>
    public Task<int> RuleIdAsync(string name) => ScalarAsync(context => context.Rules.Where(r => r.Name == name).Select(r => r.Id));

    /// <summary>Adds a Household, optionally with Persons already in it.</summary>
    /// <param name="name">The Household's name.</param>
    /// <returns>The new Household's identifier.</returns>
    public async Task<int> AddHouseholdAsync(string name)
    {
        await using var context = Context();
        var household = new Household { Name = name, Address = "1 Invented Lane" };
        context.Households.Add(household);
        await context.SaveChangesAsync();
        return household.Id;
    }

    /// <summary>
    /// Adds a Person. With no Household given, the Person gets a Household of their own, so every Person has exactly
    /// one.
    /// </summary>
    /// <param name="firstName">An invented first name.</param>
    /// <param name="lastName">An invented last name.</param>
    /// <param name="householdId">The Household, or <see langword="null"/> for a new one.</param>
    /// <param name="status">The Membership status's name.</param>
    /// <returns>The new Person's identifier.</returns>
    public async Task<int> AddPersonAsync(string firstName, string lastName, int? householdId = null, string status = "Member")
    {
        householdId ??= await AddHouseholdAsync(lastName);
        var statusId = await MembershipStatusIdAsync(status);
        await using var context = Context();
        var sourceSystemId = await context.SourceSystems.Select(s => s.Id).SingleAsync();
        var person = new Person
        {
            FirstName = firstName,
            LastName = lastName,
            SourceSystemId = sourceSystemId,
            SourcePersonId = $"T-{++personCounter:D4}",
            HouseholdId = householdId.Value,
            MembershipStatusId = statusId,
            MembershipStatusSetOn = new DateOnly(2020, 1, 1),
        };
        context.Persons.Add(person);
        await context.SaveChangesAsync();
        return person.Id;
    }

    /// <summary>Adds a Team whose Caregivers are the given Persons, in order, with the first as its Coordinator.</summary>
    /// <param name="name">The Team's name.</param>
    /// <param name="type">The Team type.</param>
    /// <param name="caregiverIds">The Caregivers, in the Team's order. The first is made Coordinator.</param>
    /// <returns>The new Team's identifier.</returns>
    public async Task<int> AddTeamAsync(string name, TeamType type, params int[] caregiverIds)
    {
        await using var context = Context();
        var team = new Team
        {
            Name = name,
            Type = type,
            SortOrder = 99,
            CoordinatorId = caregiverIds.Length > 0 ? caregiverIds[0] : null,
            Caregivers = caregiverIds.Select((personId, index) => new TeamCaregiver { PersonId = personId, Position = index + 1 }).ToList(),
        };
        context.Teams.Add(team);
        await context.SaveChangesAsync();
        return team.Id;
    }

    /// <summary>Adds a completed Visit by one Caregiver to the given Visitees, for the given Team.</summary>
    /// <param name="caregiverId">The Caregiver.</param>
    /// <param name="teamId">The Team the Connection is made for.</param>
    /// <param name="date">The day it happened.</param>
    /// <param name="visiteeIds">The Visitees. At least one.</param>
    /// <returns>The new Connection's identifier.</returns>
    public async Task<int> AddConnectionAsync(int caregiverId, int teamId, DateOnly date, params int[] visiteeIds)
    {
        var kindId = await KindIdAsync("Visit");
        var reasonId = await ReasonIdAsync("We Care");
        await using var context = Context();
        var connection = new Connection
        {
            Date = date,
            CaregiverId = caregiverId,
            KindId = kindId,
            ReasonId = reasonId,
            Outcome = Outcome.Completed,
            TeamId = teamId,
            LoggedByLoginId = AdminLoginId,
            LoggedAt = test.Clock.GetUtcNow(),
            Visitees = visiteeIds.Select(personId => new ConnectionVisitee { PersonId = personId }).ToList(),
        };
        context.Connections.Add(connection);
        await context.SaveChangesAsync();
        return connection.Id;
    }

    private async Task<int> ScalarAsync(Func<ChurchConnectionsContext, IQueryable<int>> query)
    {
        await using var context = Context();
        return await query(context).SingleAsync();
    }
}
