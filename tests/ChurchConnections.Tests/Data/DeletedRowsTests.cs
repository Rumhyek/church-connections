using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Data;

/// <summary>Nothing referenced by history is erased: it is marked <c>IsDeleted</c> and hidden by the context (ADR 0009).</summary>
public class DeletedRowsTests : DatabaseTest
{
    [Fact]
    public async Task A_deleted_Person_is_absent_from_a_normal_query_and_present_when_a_history_read_asks()
    {
        var church = await NewChurchAsync();
        var kept = await church.AddPersonAsync("Ada", "Keptname");
        var removed = await church.AddPersonAsync("Bea", "Removedname");
        await using (var context = church.Context())
        {
            (await context.Persons.SingleAsync(p => p.Id == removed)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        await using var read = church.Context();

        Assert.Equal([kept], await read.Persons.Select(p => p.Id).ToListAsync());
        Assert.Equal([kept, removed], await read.Persons.IncludingDeleted().Select(p => p.Id).OrderBy(id => id).ToListAsync());
    }

    [Fact]
    public async Task A_Connection_whose_Kind_was_later_deleted_still_shows_that_Kind_in_a_history_read()
    {
        var church = await NewChurchAsync();
        var caregiver = await church.AddPersonAsync("Ada", "Caregiver");
        var visitee = await church.AddPersonAsync("Bea", "Visitee");
        var team = await church.TeamIdAsync("We Care Committee");
        var connectionId = await church.AddConnectionAsync(caregiver, team, new DateOnly(2026, 12, 1), visitee);
        var kindId = await church.KindIdAsync("Visit");
        await using (var context = church.Context())
        {
            (await context.Kinds.SingleAsync(k => k.Id == kindId)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        await using var read = church.Context();
        var shown = await read.Connections.IncludingDeleted()
            .Where(c => c.Id == connectionId && !c.IsDeleted)
            .Select(c => c.Kind!.Name)
            .SingleAsync();

        Assert.Equal("Visit", shown);
        Assert.DoesNotContain(await read.Kinds.ToListAsync(), kind => kind.Name == "Visit");
    }

    [Fact]
    public async Task A_removed_Connection_is_hidden_from_a_normal_query_but_kept()
    {
        var church = await NewChurchAsync();
        var caregiver = await church.AddPersonAsync("Ada", "Caregiver");
        var visitee = await church.AddPersonAsync("Bea", "Visitee");
        var team = await church.TeamIdAsync("We Care Committee");
        var connectionId = await church.AddConnectionAsync(caregiver, team, new DateOnly(2026, 12, 1), visitee);
        await using (var context = church.Context())
        {
            (await context.Connections.SingleAsync(c => c.Id == connectionId)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        await using var read = church.Context();

        Assert.Empty(await read.Connections.ToListAsync());
        Assert.Single(await read.Connections.IncludingDeleted().ToListAsync());
    }

    [Fact]
    public async Task Lifting_the_deleted_filter_does_not_lift_the_church_filter()
    {
        var first = await NewChurchAsync("First Invented Church");
        var second = await NewChurchAsync("Second Invented Church");
        var secondPerson = await second.AddPersonAsync("Bea", "Secondchurch");
        await using (var context = second.Context())
        {
            (await context.Persons.SingleAsync(p => p.Id == secondPerson)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        await using var read = first.Context();

        Assert.Empty(await read.Persons.IncludingDeleted().ToListAsync());
    }

    [Fact]
    public void Lifting_the_church_filter_needs_a_stated_reason()
    {
        using var context = Context(churchId: null);

        Assert.Throws<ArgumentException>(() => context.Persons.AcrossChurches(" "));
    }

    [Fact]
    public async Task Every_entity_that_history_refers_to_is_soft_deletable_and_every_soft_deletable_entity_is_listed()
    {
        // The spec names these. A table added later is added to the list on purpose, not by accident.
        string[] expected =
        [
            "Person", "Household", "Connection", "Rule", "Team", "TeamCaregiver", "Kind", "Reason", "MembershipStatus",
            "CircumstanceType", "CustomFieldDefinition", "Role", "Login", "StandingAssignment", "Assignment",
        ];
        await using var context = Context(churchId: null);

        var actual = context.Model.GetEntityTypes()
            .Where(t => typeof(ISoftDeletable).IsAssignableFrom(t.ClrType))
            .Select(t => t.ClrType.Name)
            .Order()
            .ToList();

        Assert.Equal(expected.Order().ToList(), actual);
    }
}
