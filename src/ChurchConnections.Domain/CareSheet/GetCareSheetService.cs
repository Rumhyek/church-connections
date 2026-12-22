using System.Globalization;
using ChurchConnections.Abstractions.CareSheet;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.RulesModule;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.CareSheet;

/// <summary>
/// Gets what the Care sheet prints for a Team. State, Lateness, order, counts, who is going and Suggestions come from
/// <see cref="TeamCare"/>, <see cref="StandingVisits"/> and <see cref="CareSuggestions"/> and are never worked out here;
/// this Service adds the names, the Timeline and the words. Everything is read for <see cref="FieldContext.Print"/> and
/// passed through <see cref="FieldAccess"/> before it leaves Domain. It is built from the same loaded data as
/// <see cref="GetCareListService"/> and <see cref="MyVisits.GetMyVisitsService"/>, so the entries and their order are
/// theirs. See <see cref="IGetCareSheetService"/>.
/// </summary>
/// <param name="contexts">Makes the context that reads names and Connections.</param>
/// <param name="snapshots">Loads the church's data for the rules module.</param>
/// <param name="authorize">Asks whether the caller may see Care lists.</param>
/// <param name="fieldAccess">Makes the print privacy scope for the read.</param>
/// <param name="timelineLength">Reads the Timeline length from Settings.</param>
/// <param name="time">The clock.</param>
public sealed class GetCareSheetService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    ILoadCareSnapshotProcessor snapshots,
    IAuthorizeActionProcessor authorize,
    IGetFieldAccessProcessor fieldAccess,
    IGetTimelineLengthService timelineLength,
    TimeProvider time) : IGetCareSheetService
{
    private const string NoCaregiverName = "No Caregiver yet";

    /// <inheritdoc />
    public async Task<PrintedCareSheets> GetAsync(int teamId, CancellationToken cancellationToken = default)
    {
        await authorize.RequireAsync(Permission.SeeCareLists, cancellationToken);
        var scope = await fieldAccess.GetAsync(FieldContext.Print, cancellationToken);
        var months = await timelineLength.GetAsync(cancellationToken);

        var loaded = await snapshots.LoadAsync(cancellationToken);
        var snapshot = loaded.Snapshot;
        var today = ChurchDay.Today(time);
        var team = snapshot.Teams.FirstOrDefault(t => t.Id == teamId) ?? throw new ArgumentException("There is no such Team.", nameof(teamId));

        var whole = TeamCare.Build(snapshot, loaded.FineTuning, today, teamId);
        var standing = team.Type == TeamType.Standing ? StandingVisits.Build(snapshot, loaded.FineTuning, today, teamId) : null;
        var byCaregiver = standing is { Caregivers.Count: > 1 };

        var printed = whole.Rows.Where(r => r.Rank != CareRank.Current).ToList();
        var suggestions = team.Type == TeamType.Committee
            ? CareSuggestions.ForTeam(snapshot, loaded.FineTuning, today, teamId).ToDictionary(s => s.RowKey, s => s.CaregiverId)
            : [];

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);
        var teamName = await context.Teams.Where(t => t.Id == teamId).Select(t => t.Name).SingleAsync(cancellationToken);
        var details = await CareSheetDetails.LoadAsync(context, snapshot, printed, today, months, scope, cancellationToken);

        PrintedEntry EntryOf(CareRow row, bool showGoing) =>
            details.Entry(row, suggestions.TryGetValue(row.Key, out var suggested) ? suggested : null, showGoing);

        var sheets = new List<PrintedSheet>();
        IReadOnlyList<PrintedSummaryLine>? summary = null;
        if (!byCaregiver)
        {
            var showGoing = team.Type == TeamType.Committee;
            sheets.Add(new PrintedSheet(
                teamName, null, Counts(whole.Rows, alwaysShowNeeds: showGoing), showGoing,
                Groups(whole.Rows, row => EntryOf(row, showGoing))));
        }
        else
        {
            var lines = new List<PrintedSummaryLine>();
            foreach (var list in standing!.Caregivers)
            {
                var name = details.PersonName(list.CaregiverId!.Value);
                sheets.Add(new PrintedSheet(name, teamName, Counts(list.Rows, alwaysShowNeeds: false), false, Groups(list.Rows, row => EntryOf(row, false))));
                lines.Add(Line(name, list.Rows, noCaregiver: false));
            }

            if (standing.NoCaregiver is { } nobody)
            {
                // Households nobody holds are a summary line to settle at the table, not a visit to print. A Need is a visit
                // someone has asked for, so one that nobody holds has a sheet of its own and cannot be lost on paper.
                if (nobody.Rows.Any(r => r.Rank != CareRank.Need))
                {
                    lines.Add(Line(NoCaregiverName, nobody.Rows, noCaregiver: true));
                }

                var needs = nobody.Rows.Where(r => r.Rank == CareRank.Need).ToList();
                if (needs.Count > 0)
                {
                    sheets.Add(new PrintedSheet(NoCaregiverName, teamName, Counts(needs, alwaysShowNeeds: false), false, Groups(needs, row => EntryOf(row, false))));
                }
            }

            summary = lines;
        }

        var marks = sheets.SelectMany(s => s.Groups).SelectMany(g => g.Entries).SelectMany(e => e.Timeline);
        return new PrintedCareSheets(
            teamId, teamName, team.Type, today.ToString("MMMM yyyy", CultureInfo.InvariantCulture), today, months,
            sheets, summary, details.LegendKinds(marks));
    }

    private static PrintedCounts Counts(IReadOnlyList<CareRow> rows, bool alwaysShowNeeds)
    {
        var needs = rows.Count(r => r.Rank == CareRank.Need);
        return new PrintedCounts(
            alwaysShowNeeds || needs > 0 ? needs : null,
            rows.Count(r => r.Rank == CareRank.Overdue),
            rows.Count(r => r.Rank == CareRank.DueSoon),
            rows.Count(r => r.Rank == CareRank.Current));
    }

    /// <summary>The non-empty groups in print order. The rows arrive in the rules module's order and a filter keeps it.</summary>
    private static List<PrintedGroup> Groups(IReadOnlyList<CareRow> rows, Func<CareRow, PrintedEntry> entryOf)
    {
        var groups = new List<PrintedGroup>();
        foreach (var (kind, rank) in new[] { (PrintedGroupKind.Needs, CareRank.Need), (PrintedGroupKind.Overdue, CareRank.Overdue), (PrintedGroupKind.DueSoon, CareRank.DueSoon) })
        {
            var entries = rows.Where(r => r.Rank == rank).Select(entryOf).ToList();
            if (entries.Count > 0)
            {
                groups.Add(new PrintedGroup(kind, entries));
            }
        }

        return groups;
    }

    /// <summary>A summary line: how many Households or Persons are held and how they stand. Needs are not Households and are not counted.</summary>
    private static PrintedSummaryLine Line(string name, IReadOnlyList<CareRow> rows, bool noCaregiver)
    {
        var ruled = rows.Where(r => r.Rank != CareRank.Need).ToList();
        return new PrintedSummaryLine(
            name,
            ruled.Select(r => r.Subject).Distinct().Count(),
            ruled.Count(r => r.Rank == CareRank.Overdue),
            ruled.Count(r => r.Rank == CareRank.DueSoon),
            ruled.Count(r => r.Rank == CareRank.Current),
            noCaregiver);
    }
}
