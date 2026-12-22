using System.Reflection;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Data;

/// <summary>No query returns another church's rows, and no save writes them (ADR 0008).</summary>
public class ChurchScopingTests : DatabaseTest
{
    private static readonly MethodInfo CountByChurchMethod =
        typeof(ChurchScopingTests).GetMethod(nameof(CountByChurchAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static IEnumerable<Type> ChurchScopedTypes()
    {
        using var context = ChurchConnectionsContext.ForChurch(
            new DbContextOptionsBuilder<ChurchConnectionsContext>().UseNpgsql("Host=unused").Options, null, null, TimeProvider.System);
        return context.Model.GetEntityTypes()
            .Select(type => type.ClrType)
            .Where(type => typeof(IChurchScoped).IsAssignableFrom(type))
            .ToList();
    }

    public static TheoryData<string> EveryChurchScopedEntity()
    {
        var data = new TheoryData<string>();
        foreach (var type in ChurchScopedTypes())
        {
            data.Add(type.Name);
        }

        return data;
    }

    [Fact]
    public void Every_church_scoped_entity_has_the_church_filter_and_every_soft_deletable_one_has_the_deleted_filter()
    {
        using var context = ChurchConnectionsContext.ForChurch(
            new DbContextOptionsBuilder<ChurchConnectionsContext>().UseNpgsql("Host=unused").Options, null, null, TimeProvider.System);

        foreach (var entityType in context.Model.GetEntityTypes().Where(t => t.BaseType is null))
        {
            var filters = entityType.GetDeclaredQueryFilters().Select(f => f.Key).ToList();
            Assert.Equal(typeof(IChurchScoped).IsAssignableFrom(entityType.ClrType), filters.Contains(QueryFilterExtensions.ChurchFilter));
            Assert.Equal(typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType), filters.Contains(QueryFilterExtensions.SoftDeleteFilter));
        }
    }

    [Fact]
    public void There_are_church_scoped_entities_to_test()
    {
        Assert.True(ChurchScopedTypes().Count() > 30);
    }

    [Fact]
    public async Task The_two_churches_the_generic_test_compares_both_hold_rows_to_hide()
    {
        var first = await NewChurchAsync("First Invented Church");
        var second = await NewChurchAsync("Second Invented Church");
        await first.AddPersonAsync("Ada", "Firstchurch");
        await second.AddPersonAsync("Bea", "Secondchurch");

        foreach (var church in new[] { first, second })
        {
            await using var context = church.Context();
            Assert.True(await context.Persons.AnyAsync());
            Assert.True(await context.Kinds.AnyAsync());
            Assert.True(await context.Rules.AnyAsync());
            Assert.True(await context.Logins.AnyAsync());
        }
    }

    [Theory]
    [MemberData(nameof(EveryChurchScopedEntity))]
    public async Task Every_church_scoped_entity_returns_only_the_current_churchs_rows_and_none_without_a_church(string entityName)
    {
        var type = ChurchScopedTypes().Single(t => t.Name == entityName);
        var first = await NewChurchAsync("First Invented Church");
        var second = await NewChurchAsync("Second Invented Church");
        await first.AddPersonAsync("Ada", "Firstchurch");
        await second.AddPersonAsync("Bea", "Secondchurch");

        var counts = await (Task<Counts>)CountByChurchMethod.MakeGenericMethod(type)
            .Invoke(null, [this, first.Id, second.Id])!;

        Assert.Equal(counts.FirstChurchRows, counts.VisibleToFirst);
        Assert.Equal(counts.SecondChurchRows, counts.VisibleToSecond);
        Assert.Equal(0, counts.VisibleToNoChurch);
    }

    private static async Task<Counts> CountByChurchAsync<T>(ChurchScopingTests test, int firstId, int secondId)
        where T : class
    {
        await using var first = test.OpenContext(firstId);
        await using var second = test.OpenContext(secondId);
        await using var none = test.OpenContext(null);

        var all = await first.Set<T>().AcrossChurches("A test counts every church's rows to compare with what the filter returns.").IncludingDeleted()
            .Select(row => ((IChurchScoped)row).ChurchId).ToListAsync();
        return new Counts(
            all.Count(id => id == firstId),
            all.Count(id => id == secondId),
            await first.Set<T>().IncludingDeleted().CountAsync(),
            await second.Set<T>().IncludingDeleted().CountAsync(),
            await none.Set<T>().IncludingDeleted().CountAsync());
    }

    [Fact]
    public async Task A_new_row_gets_the_current_churchs_id()
    {
        var church = await NewChurchAsync();
        await using var context = church.Context();
        var household = new Household { Name = "Newly Added" };

        context.Households.Add(household);
        await context.SaveChangesAsync();

        Assert.Equal(church.Id, household.ChurchId);
    }

    [Fact]
    public async Task Saving_a_row_that_carries_another_churchs_id_is_refused()
    {
        var first = await NewChurchAsync("First Invented Church");
        var second = await NewChurchAsync("Second Invented Church");
        await using var context = first.Context();
        context.Households.Add(new Household { Name = "Smuggled", ChurchId = second.Id });

        await Assert.ThrowsAsync<ChurchScopeException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Changing_a_rows_church_id_to_another_church_is_refused()
    {
        var first = await NewChurchAsync("First Invented Church");
        var second = await NewChurchAsync("Second Invented Church");
        var householdId = await first.AddHouseholdAsync("Moving");
        await using var context = first.Context();
        var household = await context.Households.SingleAsync(h => h.Id == householdId);

        household.ChurchId = second.Id;

        await Assert.ThrowsAsync<ChurchScopeException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Saving_a_church_scoped_row_with_no_current_church_is_refused()
    {
        await NewChurchAsync();
        await using var context = Context(churchId: null);
        context.Households.Add(new Household { Name = "Orphan" });

        await Assert.ThrowsAsync<ChurchScopeException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Another_churchs_row_cannot_be_found_even_by_its_key()
    {
        var first = await NewChurchAsync("First Invented Church");
        var second = await NewChurchAsync("Second Invented Church");
        var secondPersonId = await second.AddPersonAsync("Bea", "Secondchurch");
        await using var context = first.Context();

        var found = await context.Persons.FindAsync(secondPersonId);
        var queried = await context.Persons.SingleOrDefaultAsync(p => p.Id == secondPersonId);

        Assert.Null(queried);
        Assert.Null(found);
    }

    private sealed record Counts(int FirstChurchRows, int SecondChurchRows, int VisibleToFirst, int VisibleToSecond, int VisibleToNoChurch);
}
