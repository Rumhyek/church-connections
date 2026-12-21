using System.Text.Json;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Data;

/// <summary>
/// Every change to a Connection, Circumstance, Assignment, Standing assignment or Rule is recorded with who made it,
/// when, and the values before and after, written by the context and never by a caller (ADR 0009).
/// </summary>
public class AuditTests : DatabaseTest
{
    private static readonly DateOnly Day = new(2026, 12, 1);

    private static async Task<List<AuditEntry>> AuditOfAsync(TestChurch church, string recordType, int recordId)
    {
        await using var context = church.Context();
        return await context.AuditEntries.Where(e => e.RecordType == recordType && e.RecordId == recordId).OrderBy(e => e.Id).ToListAsync();
    }

    private static JsonElement Values(string? json) => JsonDocument.Parse(json ?? throw new Xunit.Sdk.XunitException("Expected values, found none.")).RootElement;

    private async Task<(TestChurch Church, int Caregiver, int Visitee, int Team)> SmallChurchAsync()
    {
        var church = await NewChurchAsync();
        var caregiver = await church.AddPersonAsync("Ada", "Caregiver");
        var visitee = await church.AddPersonAsync("Bea", "Visitee");
        var team = await church.AddTeamAsync("Visiting Team", TeamType.Committee, caregiver);
        return (church, caregiver, visitee, team);
    }

    [Fact]
    public async Task Adding_a_Connection_writes_one_entry_with_the_actor_the_time_and_the_new_values()
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        Clock.SetUtcNow(new DateTimeOffset(2026, 12, 21, 9, 30, 0, TimeSpan.Zero));
        var connectionId = await church.AddConnectionAsync(caregiver, team, Day, visitee);

        var entry = Assert.Single(await AuditOfAsync(church, "Connection", connectionId));

        Assert.Equal(AuditAction.Added, entry.Action);
        Assert.Equal(church.AdminLoginId, entry.LoginId);
        Assert.Equal(church.Id, entry.ChurchId);
        Assert.Equal(new DateTimeOffset(2026, 12, 21, 9, 30, 0, TimeSpan.Zero), entry.OccurredAt);
        Assert.Null(entry.BeforeJson);
        var after = Values(entry.AfterJson);
        Assert.Equal("Completed", after.GetProperty("Outcome").GetString());
        Assert.Equal("2026-12-01", after.GetProperty("Date").GetString());
        Assert.Equal(caregiver, after.GetProperty("CaregiverId").GetInt32());
        Assert.Equal([visitee], after.GetProperty("VisiteeIds").EnumerateArray().Select(v => v.GetInt32()));
    }

    [Fact]
    public async Task Changing_a_Connection_records_only_the_values_that_changed_before_and_after()
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        var connectionId = await church.AddConnectionAsync(caregiver, team, Day, visitee);
        await using (var context = church.Context())
        {
            var connection = await context.Connections.SingleAsync(c => c.Id == connectionId);
            connection.Outcome = Outcome.Attempted;
            connection.ArrivalFace = 2;
            await context.SaveChangesAsync();
        }

        var entries = await AuditOfAsync(church, "Connection", connectionId);

        var entry = entries.Last();
        Assert.Equal(2, entries.Count);
        Assert.Equal(AuditAction.Changed, entry.Action);
        var before = Values(entry.BeforeJson);
        var after = Values(entry.AfterJson);
        Assert.Equal("Completed", before.GetProperty("Outcome").GetString());
        Assert.Equal("Attempted", after.GetProperty("Outcome").GetString());
        Assert.Equal(JsonValueKind.Null, before.GetProperty("ArrivalFace").ValueKind);
        Assert.Equal(2, after.GetProperty("ArrivalFace").GetInt32());
        Assert.False(after.TryGetProperty("Date", out _));
    }

    [Fact]
    public async Task Removing_a_Connection_by_marking_it_deleted_is_audited_as_removal()
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        var connectionId = await church.AddConnectionAsync(caregiver, team, Day, visitee);
        await using (var context = church.Context())
        {
            (await context.Connections.SingleAsync(c => c.Id == connectionId)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var entry = (await AuditOfAsync(church, "Connection", connectionId)).Last();

        Assert.Equal(AuditAction.Removed, entry.Action);
        Assert.False(Values(entry.BeforeJson).GetProperty("IsDeleted").GetBoolean());
        Assert.True(Values(entry.AfterJson).GetProperty("IsDeleted").GetBoolean());
    }

    [Fact]
    public async Task Adding_a_Visitee_to_a_Connection_is_audited_as_a_change_to_the_Connection()
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        var another = await church.AddPersonAsync("Cy", "Another");
        var connectionId = await church.AddConnectionAsync(caregiver, team, Day, visitee);
        await using (var context = church.Context())
        {
            context.ConnectionVisitees.Add(new() { ConnectionId = connectionId, PersonId = another });
            await context.SaveChangesAsync();
        }

        var entries = await AuditOfAsync(church, "Connection", connectionId);

        Assert.Equal(2, entries.Count);
        Assert.Equal(AuditAction.Changed, entries[1].Action);
        Assert.Equal([another], Values(entries[1].AfterJson).GetProperty("VisiteeIds").EnumerateArray().Select(v => v.GetInt32()));
    }

    [Fact]
    public async Task A_Circumstance_is_audited_when_added_changed_and_removed()
    {
        var (church, _, visitee, _) = await SmallChurchAsync();
        var typeId = await church.CircumstanceTypeIdAsync("In hospital");
        int circumstanceId;
        await using (var context = church.Context())
        {
            var circumstance = new Circumstance { PersonId = visitee, CircumstanceTypeId = typeId, StartDate = Day, ReviewDate = Day.AddDays(14) };
            context.Circumstances.Add(circumstance);
            await context.SaveChangesAsync();
            circumstanceId = circumstance.Id;
        }

        await using (var context = church.Context())
        {
            (await context.Circumstances.SingleAsync(c => c.Id == circumstanceId)).ReviewDate = Day.AddDays(28);
            await context.SaveChangesAsync();
        }

        await using (var context = church.Context())
        {
            context.Circumstances.Remove(await context.Circumstances.SingleAsync(c => c.Id == circumstanceId));
            await context.SaveChangesAsync();
        }

        var entries = await AuditOfAsync(church, "Circumstance", circumstanceId);

        Assert.Equal([AuditAction.Added, AuditAction.Changed, AuditAction.Removed], entries.Select(e => e.Action));
        Assert.Equal("2026-12-15", Values(entries[1].BeforeJson).GetProperty("ReviewDate").GetString());
        Assert.Equal("2026-12-29", Values(entries[1].AfterJson).GetProperty("ReviewDate").GetString());
        Assert.Null(entries[2].AfterJson);
        Assert.Equal(visitee, Values(entries[2].BeforeJson).GetProperty("PersonId").GetInt32());
    }

    [Fact]
    public async Task An_Assignment_and_a_Standing_assignment_are_audited_including_their_removal()
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        var ruleId = await church.RuleIdAsync("Monthly home bound visit");
        int assignmentId, standingId;
        await using (var context = church.Context())
        {
            var assignment = new Assignment { CaregiverId = caregiver, RuleId = ruleId, PersonId = visitee, MadeOn = Day, MadeByLoginId = church.AdminLoginId };
            var householdId = await context.Persons.Where(p => p.Id == visitee).Select(p => p.HouseholdId).SingleAsync();
            var standing = new StandingAssignment { TeamId = team, CaregiverId = caregiver, HouseholdId = householdId, BeganOn = Day };
            context.AddRange(assignment, standing);
            await context.SaveChangesAsync();
            assignmentId = assignment.Id;
            standingId = standing.Id;
        }

        await using (var context = church.Context())
        {
            (await context.Assignments.SingleAsync(a => a.Id == assignmentId)).IsDeleted = true;
            (await context.StandingAssignments.SingleAsync(s => s.Id == standingId)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var assignmentEntries = await AuditOfAsync(church, "Assignment", assignmentId);
        var standingEntries = await AuditOfAsync(church, "StandingAssignment", standingId);

        Assert.Equal([AuditAction.Added, AuditAction.Removed], assignmentEntries.Select(e => e.Action));
        Assert.Equal([AuditAction.Added, AuditAction.Removed], standingEntries.Select(e => e.Action));
        Assert.Equal(caregiver, Values(assignmentEntries[0].AfterJson).GetProperty("CaregiverId").GetInt32());
    }

    [Fact]
    public async Task Changing_a_Rules_accepted_Kinds_is_audited_as_one_change_to_the_Rule()
    {
        var church = await NewChurchAsync();
        var ruleId = await church.RuleIdAsync("Monthly home bound visit");
        var messageId = await church.KindIdAsync("Message");
        var visitId = await church.KindIdAsync("Visit");
        await using (var context = church.Context())
        {
            var rule = await context.Rules.Include(r => r.AcceptedKinds).SingleAsync(r => r.Id == ruleId);
            rule.AcceptedKinds.Add(new RuleAcceptedKind { KindId = messageId });
            rule.AcceptedKinds.Remove(rule.AcceptedKinds.Single(k => k.KindId == visitId));
            await context.SaveChangesAsync();
        }

        var entry = (await AuditOfAsync(church, "Rule", ruleId)).Last();

        Assert.Equal(AuditAction.Changed, entry.Action);
        Assert.Equal([visitId], Values(entry.BeforeJson).GetProperty("AcceptedKindIds").EnumerateArray().Select(v => v.GetInt32()));
        Assert.Equal([messageId], Values(entry.AfterJson).GetProperty("AcceptedKindIds").EnumerateArray().Select(v => v.GetInt32()));
    }

    [Fact]
    public async Task Changing_and_retiring_a_Rule_are_audited()
    {
        var church = await NewChurchAsync();
        var ruleId = await church.RuleIdAsync("Weekly hospital visit");
        await using (var context = church.Context())
        {
            (await context.Rules.SingleAsync(r => r.Id == ruleId)).IntervalDays = 14;
            await context.SaveChangesAsync();
        }

        await using (var context = church.Context())
        {
            (await context.Rules.SingleAsync(r => r.Id == ruleId)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var entries = await AuditOfAsync(church, "Rule", ruleId);

        Assert.Equal([AuditAction.Added, AuditAction.Changed, AuditAction.Removed], entries.Select(e => e.Action));
        Assert.Equal(7, Values(entries[1].BeforeJson).GetProperty("IntervalDays").GetInt32());
        Assert.Equal(14, Values(entries[1].AfterJson).GetProperty("IntervalDays").GetInt32());
    }

    [Fact]
    public async Task Changing_an_entity_outside_the_audited_list_writes_nothing()
    {
        var church = await NewChurchAsync();
        await using (var context = church.Context())
        {
            var before = await context.AuditEntries.CountAsync();
            var personId = await church.AddPersonAsync("Ada", "Plainperson");
            (await context.Persons.SingleAsync(p => p.Id == personId)).Phone = "555-0100";
            (await context.Kinds.FirstAsync()).Name = "Renamed";
            await context.SaveChangesAsync();

            Assert.Equal(before, await context.AuditEntries.CountAsync());
        }
    }

    [Fact]
    public async Task A_save_that_changes_nothing_audited_does_not_write_an_entry()
    {
        var (church, caregiver, visitee, team) = await SmallChurchAsync();
        var connectionId = await church.AddConnectionAsync(caregiver, team, Day, visitee);
        await using var context = church.Context();
        var connection = await context.Connections.SingleAsync(c => c.Id == connectionId);

        connection.Outcome = connection.Outcome;
        await context.SaveChangesAsync();

        Assert.Single(await AuditOfAsync(church, "Connection", connectionId));
    }
}
