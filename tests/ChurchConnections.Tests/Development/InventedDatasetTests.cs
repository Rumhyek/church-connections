using ChurchConnections.Abstractions.Import;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Development;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ChurchConnections.Tests.Development;

/// <summary>
/// The invented dataset has enough in it to show every state and every empty case, is the same on every run, and
/// discloses nobody. Each test names one of the cases the data model issue lists.
/// </summary>
public class InventedDatasetTests : DatabaseTest
{
    private static readonly DateOnly Reference = PostgresServer.InventedReferenceDate;

    protected override DatabaseTemplate Template => DatabaseTemplate.InventedChurch;

    private ChurchConnectionsContext Invented()
    {
        using var unscoped = Context(churchId: null);
        var churchId = unscoped.Churches.OrderBy(c => c.Id).Select(c => c.Id).First();
        return Context(churchId);
    }

    [Fact]
    public async Task It_loads_one_church_with_its_configuration_and_a_second_small_church()
    {
        await using var context = Context(churchId: null);

        var churches = await context.Churches.OrderBy(c => c.Id).ToListAsync();

        Assert.Equal(2, churches.Count);
        await using var first = Context(churches[0].Id);
        await using var second = Context(churches[1].Id);
        Assert.True(await first.Persons.CountAsync() > 100);
        Assert.InRange(await second.Persons.CountAsync(), 1, 10);
        Assert.Equal(4, await second.Kinds.CountAsync());
    }

    [Fact]
    public async Task It_is_identical_on_two_runs_with_the_same_reference_date()
    {
        await using var first = await PostgresServer.CreateDatabaseAsync(DatabaseTemplate.Empty);
        await using var second = await PostgresServer.CreateDatabaseAsync(DatabaseTemplate.Empty);

        foreach (var database in new[] { first, second })
        {
            var processor = new LoadInventedChurchProcessor(database.Options, Clock);
            await processor.LoadAsync(Reference);
        }

        var firstRun = await FingerprintAsync(first);
        var secondRun = await FingerprintAsync(second);
        Assert.Equal(firstRun.Keys.Order(), secondRun.Keys.Order());
        var differing = firstRun.Where(table => secondRun[table.Key] != table.Value).Select(table => table.Key).ToList();
        Assert.Empty(differing);
    }

    [Fact]
    public async Task A_different_reference_date_moves_every_date_with_it()
    {
        await using var other = await PostgresServer.CreateDatabaseAsync(DatabaseTemplate.Empty);
        await new LoadInventedChurchProcessor(other.Options, Clock).LoadAsync(Reference.AddDays(100));

        await using var context = new ChurchConnectionsContext(other.Options, new FixedChurchAndLoginProcessor(1), Clock);
        var latest = await context.Connections.MaxAsync(c => c.Date);
        await using var template = Invented();
        var templateLatest = await template.Connections.MaxAsync(c => c.Date);

        Assert.Equal(templateLatest.AddDays(100), latest);
    }

    private static async Task<Dictionary<string, string>> FingerprintAsync(TestDatabase database)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        var tables = new List<string>();
        await using (var list = new NpgsqlCommand(
            "SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE' " +
            "AND table_name NOT IN ('__EFMigrationsHistory', 'AuditEntries') ORDER BY table_name", connection))
        await using (var reader = await list.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                tables.Add(reader.GetString(0));
            }
        }

        var parts = new Dictionary<string, string>();
        foreach (var table in tables)
        {
            // The table names come from information_schema just above, never from a caller.
            await using var command = new NpgsqlCommand(
                $"SELECT coalesce(md5(string_agg(to_jsonb(t)::text, '|' ORDER BY to_jsonb(t)::text)), '') FROM \"{table}\" t", connection);
            parts[table] = (string)(await command.ExecuteScalarAsync())!;
        }

        return parts;
    }

    [Fact]
    public async Task There_are_Households_of_one_two_and_several_Persons_including_children()
    {
        await using var context = Invented();

        var sizes = await context.Households.Select(h => h.Persons.Count).ToListAsync();

        Assert.Contains(1, sizes);
        Assert.Contains(2, sizes);
        Assert.Contains(sizes, size => size >= 4);
        Assert.True(await context.Persons.AnyAsync(p => p.MembershipStatus!.Name == "Child"));
    }

    [Fact]
    public async Task One_Elder_holds_about_fifty_Households_and_some_Households_have_no_Caregiver_yet()
    {
        await using var context = Invented();

        var perCaregiver = await context.StandingAssignments
            .Where(s => s.Team!.Name == "Elders" && s.HouseholdId != null)
            .GroupBy(s => s.CaregiverId).Select(g => g.Count()).ToListAsync();
        var activeHouseholds = await context.Households.CountAsync(h => h.Persons.Any(p => p.MembershipStatus!.CountsAsActive));
        var withCaregiver = await context.StandingAssignments.Where(s => s.HouseholdId != null).Select(s => s.HouseholdId).Distinct().CountAsync();

        Assert.InRange(perCaregiver.Max(), 45, 55);
        Assert.True(activeHouseholds > withCaregiver);
        Assert.True(await context.StandingAssignments.AnyAsync(s => s.PersonId != null), "A single-Person exception.");
    }

    [Fact]
    public async Task The_Committee_Team_has_home_bound_Persons_some_with_an_Assignment_and_some_without()
    {
        await using var context = Invented();
        var ruleId = await context.Rules.Where(r => r.Name == "Monthly home bound visit").Select(r => r.Id).SingleAsync();

        var homeBound = await context.Circumstances.Where(c => c.CircumstanceType!.Name == "Home bound").Select(c => c.PersonId).ToListAsync();
        var assigned = await context.Assignments.Where(a => a.RuleId == ruleId).Select(a => a.PersonId!.Value).ToListAsync();

        Assert.Equal(TeamType.Committee, await context.Teams.Where(t => t.Name == "We Care Committee").Select(t => t.Type).SingleAsync());
        Assert.True(homeBound.Count >= 5);
        Assert.NotEmpty(assigned);
        Assert.NotEmpty(homeBound.Except(assigned));
    }

    [Fact]
    public async Task There_is_a_Team_of_one_Caregiver_and_every_Team_has_a_Coordinator_and_one_Person_coordinates_two()
    {
        await using var context = Invented();

        var teams = await context.Teams.Select(t => new { t.Name, t.CoordinatorId, Caregivers = t.Caregivers.Count }).ToListAsync();

        Assert.Contains(teams, t => t.Caregivers == 1);
        Assert.All(teams, t => Assert.NotNull(t.CoordinatorId));
        Assert.Contains(teams.GroupBy(t => t.CoordinatorId), g => g.Count() == 2);
    }

    [Fact]
    public async Task The_five_kinds_of_Need_are_all_present()
    {
        await using var context = Invented();
        var needs = await context.Needs.Select(n => new
        {
            n.Id, n.ClosedOn, ReasonSensitive = n.Reason!.IsSensitive,
            Completed = context.Connections.Any(c => c.NeedId == n.Id && c.Outcome == Outcome.Completed),
            Attempted = context.Connections.Any(c => c.NeedId == n.Id && c.Outcome == Outcome.Attempted),
        }).ToListAsync();

        Assert.Contains(needs, n => n.ClosedOn == null && !n.Completed && !n.Attempted);
        Assert.Contains(needs, n => n.ClosedOn == null && n.Completed);
        Assert.Contains(needs, n => n.ClosedOn == null && n.Attempted && !n.Completed);
        Assert.Contains(needs, n => n.ClosedOn != null);
        Assert.Contains(needs, n => n.ReasonSensitive);
    }

    [Fact]
    public async Task Connections_take_their_Team_from_a_Rule_from_a_Need_or_from_the_choice_of_the_person_logging()
    {
        await using var context = Invented();

        var fromNeed = await context.Connections.Where(c => c.NeedId != null).Select(c => new { c.TeamId, NeedTeam = c.Need!.TeamId }).ToListAsync();
        var twoTeamCaregiver = await context.TeamCaregivers.GroupBy(c => c.PersonId).Where(g => g.Count() == 2).Select(g => g.Key).ToListAsync();

        Assert.NotEmpty(fromNeed);
        Assert.All(fromNeed, c => Assert.Equal(c.NeedTeam, c.TeamId));
        Assert.True(await context.Connections.CountAsync(c => c.NeedId == null) > 40, "Connections made for a Rule.");
        Assert.True(await context.Connections.AnyAsync(c => twoTeamCaregiver.Contains(c.CaregiverId) && c.NeedId == null && c.Reason!.Name == "Communion"),
            "A Connection by a Caregiver on two Teams, with the Team chosen by the person logging.");
    }

    [Fact]
    public async Task A_Person_a_Rule_began_covering_recently_has_never_been_visited()
    {
        await using var context = Invented();

        var recent = await context.Circumstances
            .Where(c => c.StartDate >= Reference.AddDays(-7))
            .Select(c => new { c.PersonId, Visited = context.ConnectionVisitees.Any(v => v.PersonId == c.PersonId) })
            .ToListAsync();

        Assert.Contains(recent, c => !c.Visited);
    }

    [Fact]
    public async Task Coverage_counts_span_several_months_with_one_month_missing()
    {
        await using var context = Invented();

        var months = await context.RuleCoverageCounts.Select(c => c.Month).Distinct().OrderBy(m => m).ToListAsync();

        Assert.True(months.Count >= 5);
        var expectedSpan = (months[^1].Year - months[0].Year) * 12 + months[^1].Month - months[0].Month + 1;
        Assert.True(expectedSpan > months.Count, "A month inside the span has no row.");
        Assert.Equal(months, await context.UncoveredCounts.Select(c => c.Month).OrderBy(m => m).ToListAsync());
    }

    [Fact]
    public async Task A_home_bound_Person_can_be_Current_under_one_Rule_and_Overdue_under_another()
    {
        await using var context = Invented();
        var weCareRule = await context.Rules.Where(r => r.Name == "Monthly home bound visit").Select(r => r.Id).SingleAsync();

        var homeBound = await context.Circumstances.Where(c => c.CircumstanceType!.Name == "Home bound").Select(c => c.PersonId).ToListAsync();
        var elderVisitedRecently = await context.Connections
            .Where(c => c.Team!.Name == "Elders" && c.Outcome == Outcome.Completed && c.Date > Reference.AddDays(-365))
            .SelectMany(c => c.Visitees.Select(v => v.PersonId)).ToListAsync();
        var weCareRecently = await context.Connections
            .Where(c => c.Team!.Name == "We Care Committee" && c.Outcome == Outcome.Completed && c.Date > Reference.AddDays(-30))
            .SelectMany(c => c.Visitees.Select(v => v.PersonId)).ToListAsync();

        Assert.Contains(homeBound, person => elderVisitedRecently.Contains(person) && !weCareRecently.Contains(person));
        Assert.True(weCareRule > 0);
    }

    [Fact]
    public async Task There_is_an_Uncovered_Person_an_active_Person_no_Rule_covers()
    {
        await using var context = Invented();

        var uncovered = await context.Persons.Where(p => p.MembershipStatus!.CountsAsActive
            && p.MembershipStatus.Name == "Regular attender"
            && !context.Circumstances.Any(c => c.PersonId == p.Id)
            && !context.Rules.Any(r => r.CoveredMembershipStatuses.Any(s => s.MembershipStatusId == p.MembershipStatusId)
                && !r.CoveredCircumstanceTypes.Any())).ToListAsync();

        Assert.NotEmpty(uncovered);
    }

    [Fact]
    public async Task Circumstances_are_ongoing_temporary_past_their_review_date_Sensitive_and_ended()
    {
        await using var context = Invented();
        var circumstances = await context.Circumstances.Select(c => new
        {
            c.ReviewDate, c.EndDate, Temporary = c.CircumstanceType!.IsTemporary, Sensitive = c.CircumstanceType.IsSensitive,
        }).ToListAsync();

        Assert.Contains(circumstances, c => !c.Temporary && c.ReviewDate == null && c.EndDate == null);
        Assert.Contains(circumstances, c => c.Temporary && c.ReviewDate > Reference);
        Assert.Contains(circumstances, c => c.Temporary && c.ReviewDate < Reference && c.EndDate == null);
        Assert.Contains(circumstances, c => c.Sensitive);
        Assert.Contains(circumstances, c => c.EndDate != null);
        Assert.True(await context.Persons.CountAsync(p => context.Circumstances.Count(c => c.PersonId == p.Id) >= 1) > 8);
    }

    [Fact]
    public async Task Each_kind_of_Preference_is_present()
    {
        await using var context = Invented();

        var kinds = await context.Preferences.Select(p => p.Kind).Distinct().ToListAsync();

        Assert.Equal(Enum.GetValues<PreferenceKind>().Order(), kinds.Order());
        Assert.NotNull(await context.Preferences.Where(p => p.Kind == PreferenceKind.NamedCaregiver).Select(p => p.NamedCaregiverId).SingleAsync());
    }

    [Fact]
    public async Task Connections_cover_every_Kind_and_Outcome_with_and_without_Mood_entered_personally_and_secondhand()
    {
        await using var context = Invented();
        var connections = await context.Connections.Select(c => new
        {
            Kind = c.Kind!.Name, c.Outcome, c.ArrivalFace, c.DepartureFace, c.MoodEnteredByCaregiver, Visitees = c.Visitees.Count,
            HouseholdSize = c.Visitees.Select(v => v.Person!.Household!.Persons.Count).Max(),
        }).ToListAsync();

        Assert.Equal(["Call", "Card", "Message", "Visit"], connections.Select(c => c.Kind).Distinct().Order());
        Assert.Equal(Enum.GetValues<Outcome>().Order(), connections.Select(c => c.Outcome).Distinct().Order());
        Assert.Contains(connections, c => c.ArrivalFace != null && c.DepartureFace != null);
        Assert.Contains(connections, c => c.ArrivalFace == null && c.DepartureFace == null);
        Assert.Contains(connections, c => c.ArrivalFace != null && c.MoodEnteredByCaregiver);
        Assert.Contains(connections, c => c.ArrivalFace != null && !c.MoodEnteredByCaregiver);
        Assert.Contains(connections, c => c.Visitees > 1 && c.Visitees == c.HouseholdSize);
    }

    [Fact]
    public async Task There_is_a_long_silence()
    {
        await using var context = Invented();

        var longest = await context.Persons
            .Select(p => context.ConnectionVisitees.Where(v => v.PersonId == p.Id).Max(v => (DateOnly?)v.Connection!.Date))
            .Where(last => last != null).MinAsync();

        Assert.True(longest < Reference.AddDays(-700));
    }

    [Fact]
    public async Task The_last_Import_is_older_than_the_reminder_age_and_flagged_a_Person()
    {
        await using var context = Invented();
        var church = await context.Churches.OrderBy(c => c.Id).FirstAsync();

        var lastRun = await context.ImportRuns.OrderByDescending(r => r.RanAt).FirstAsync();
        var flags = await context.ImportFlags.Where(f => f.ImportRunId == lastRun.Id).ToListAsync();

        Assert.True(Reference.DayNumber - DateOnly.FromDateTime(lastRun.RanAt.UtcDateTime).DayNumber > church.ImportReminderDays);
        Assert.Contains(flags, f => f.Reason == ImportFlagReason.NoLongerInSourceSystem && f.ClearedAt == null);
        Assert.True(await context.ImportRuns.CountAsync() >= 3);
        Assert.NotEmpty(await context.ImportColumnMappings.ToListAsync());
        Assert.NotEmpty(await context.CustomFieldValues.ToListAsync());
    }

    [Fact]
    public async Task Nothing_in_it_is_a_real_persons_contact_detail()
    {
        await using var context = Invented();

        var emails = await context.Persons.Where(p => p.Email != null).Select(p => p.Email!).ToListAsync();
        var phones = await context.Persons.Where(p => p.Phone != null).Select(p => p.Phone!).ToListAsync();
        var logins = await context.Logins.Select(l => l.Email!).ToListAsync();

        Assert.NotEmpty(emails);
        Assert.All(emails.Concat(logins), email => Assert.EndsWith("@example.org", email));
        Assert.All(phones, phone => Assert.StartsWith("555-01", phone));
    }
}
