using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Lookups;

/// <summary>Keeps every enum stored in the database in step with its seeded lookup table (ADR 0009).</summary>
public class EnumLookupTests : DatabaseTest
{
    /// <summary>
    /// Enums in Abstractions that are never stored: a value computed on read, the context a read is made in, and how a
    /// Service call ended.
    /// </summary>
    private static readonly Type[] NeverStored =
    [
        typeof(CareState), typeof(FieldContext), typeof(SignInCodeOutcome), typeof(InviteLoginOutcome),
        typeof(RemoveLoginOutcome), typeof(ChangeLoginRoleOutcome), typeof(LinkLoginToPersonOutcome),
        typeof(AddRoleOutcome), typeof(RemoveRoleOutcome), typeof(Abstractions.Person.PersonEditOutcome),
        typeof(SettingsSection), typeof(Abstractions.People.PeopleAttentionFilter), typeof(TeamTypeChangeEffect), typeof(ConfiguredList), typeof(Abstractions.Households.StandingChangeOutcome),
        typeof(Abstractions.Timelines.TimelineSetKind), typeof(Abstractions.Import.ImportTargetKind), typeof(Abstractions.CareSheet.PrintedGroupKind), typeof(Abstractions.Insights.InsightsPattern),
    ];

    public static TheoryData<string> StoredEnums()
    {
        var data = new TheoryData<string>();
        foreach (var (enumType, _) in LookupEnums.All)
        {
            data.Add(enumType.Name);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(StoredEnums))]
    public async Task Lookup_table_has_exactly_one_row_per_enum_value(string enumName)
    {
        var (enumType, table) = LookupEnums.All.Single(entry => entry.Enum.Name == enumName);
        await using var context = Context(churchId: null);

        // The table name comes from LookupEnums, never from a user.
#pragma warning disable EF1003
        var rows = await context.Database
            .SqlQueryRaw<LookupRow>("SELECT \"Id\" AS \"Id\", \"Name\" AS \"Name\" FROM \"" + table + "\"")
            .ToListAsync();
#pragma warning restore EF1003

        var expected = Enum.GetValues(enumType).Cast<object>()
            .Select(value => new LookupRow(Convert.ToInt32(value), value.ToString()!))
            .OrderBy(row => row.Id)
            .ToList();
        Assert.Equal(expected, rows.OrderBy(row => row.Id).ToList());
    }

    [Fact]
    public void Every_enum_in_Abstractions_is_stored_or_declared_never_stored()
    {
        var stored = LookupEnums.All.Select(entry => entry.Enum).ToHashSet();
        var unaccounted = typeof(CareState).Assembly.GetExportedTypes()
            .Where(type => type.IsEnum && !stored.Contains(type) && !NeverStored.Contains(type))
            .Select(type => type.FullName)
            .ToList();

        Assert.Empty(unaccounted);
    }

    private sealed record LookupRow(int Id, string Name);
}
