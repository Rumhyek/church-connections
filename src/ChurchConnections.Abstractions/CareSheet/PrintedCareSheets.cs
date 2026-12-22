using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Abstractions.CareSheet;

/// <summary>The groups of a Care sheet, in the order they print. The value is also the order.</summary>
public enum PrintedGroupKind
{
    /// <summary>Open Needs of the Team, oldest first.</summary>
    Needs = 1,

    /// <summary>Overdue rows, most late first.</summary>
    Overdue = 2,

    /// <summary>Due soon rows, soonest first.</summary>
    DueSoon = 3,
}

/// <summary>A Kind's mark, for the legend in the footer of a sheet.</summary>
/// <param name="Name">The Kind's name.</param>
/// <param name="Picture">The picture chosen for it.</param>
/// <param name="Color">The color chosen for it. The sheet draws every mark in black and keeps the picture.</param>
public sealed record PrintedKind(string Name, KindPicture Picture, KindColor Color);

/// <summary>One Connection on an entry's Timeline. It carries no Mood: nothing about Mood prints.</summary>
/// <param name="Date">The day it happened.</param>
/// <param name="KindName">The Kind's name.</param>
/// <param name="Picture">The Kind's picture.</param>
/// <param name="Color">The Kind's color.</param>
/// <param name="Outcome">What came of it: completed is drawn filled, attempted hollow, declined hollow with a slash.</param>
public sealed record PrintedMark(DateOnly Date, string KindName, KindPicture Picture, KindColor Color, Outcome Outcome);

/// <summary>The last Connection that counted, for the Last visit column.</summary>
/// <param name="CaregiverName">The Caregiver's short name, for example "B. Yarrowby".</param>
/// <param name="Date">The day it happened.</param>
public sealed record PrintedLastVisit(string CaregiverName, DateOnly Date);

/// <summary>One entry on a sheet: a Person or Household due under a Rule, or a Need.</summary>
/// <param name="Key">The rules module's key for the row, for example <c>need:7</c> or <c>rule:3:person:12</c>.</param>
/// <param name="Name">Who it is for: a Person's name, or a Household's name without the word "household".</param>
/// <param name="IsHousehold">Whether it is a Household, so the sheet adds the word "household" after the name.</param>
/// <param name="Why">
/// The Rule's name or the Need's text. The neutral label stands in when the Rule's Reason or Circumstance, or the Need's
/// Reason, is Sensitive. <see langword="null"/> when the field it depends on is not marked for print or the reader may
/// not see it.
/// </param>
/// <param name="LatenessText">How late the entry is, when it is due, or how long a Need has waited, for example "3 weeks late".</param>
/// <param name="IsLate">Whether the entry is a Need or Overdue, which the sheet sets in bold.</param>
/// <param name="LastVisit">The last Connection that counted toward the Rule, or for a Need the most recent completed Connection of any Kind; <see langword="null"/> prints "No one yet".</param>
/// <param name="GoingName">The short name of the Caregiver already going, or <see langword="null"/>.</param>
/// <param name="SuggestedName">The short name of the Suggestion, set only when no one is going.</param>
/// <param name="Timeline">Every Connection with the Person or Household, from any Team, within the Timeline length, oldest first.</param>
public sealed record PrintedEntry(
    string Key,
    string Name,
    bool IsHousehold,
    string? Why,
    string LatenessText,
    bool IsLate,
    PrintedLastVisit? LastVisit,
    string? GoingName,
    string? SuggestedName,
    IReadOnlyList<PrintedMark> Timeline);

/// <summary>A group of entries under one heading.</summary>
/// <param name="Kind">Which group it is.</param>
/// <param name="Entries">Its entries in order. A group with no entries is left out of the sheet.</param>
public sealed record PrintedGroup(PrintedGroupKind Kind, IReadOnlyList<PrintedEntry> Entries);

/// <summary>The counts under a sheet's header.</summary>
/// <param name="Needs">Open Needs, or <see langword="null"/> when the sheet shows no Needs count: a Caregiver's sheet with no Needs.</param>
/// <param name="Overdue">Overdue entries.</param>
/// <param name="DueSoon">Due soon entries.</param>
/// <param name="Current">Current entries, counted and never listed.</param>
public sealed record PrintedCounts(int? Needs, int Overdue, int DueSoon, int Current);

/// <summary>One printed sheet.</summary>
/// <param name="Title">The Team's name, or on a Caregiver's sheet the Caregiver's name.</param>
/// <param name="Subtitle">The Team's name on a Caregiver's sheet, otherwise <see langword="null"/>.</param>
/// <param name="Counts">The counts under the header.</param>
/// <param name="HasGoingColumn">Whether there is a Going column: a Committee Team's sheet has one, a Caregiver's does not.</param>
/// <param name="Groups">The non-empty groups in print order.</param>
public sealed record PrintedSheet(string Title, string? Subtitle, PrintedCounts Counts, bool HasGoingColumn, IReadOnlyList<PrintedGroup> Groups);

/// <summary>One Caregiver's line on the summary page: counts only, in Team order, never ranked.</summary>
/// <param name="Name">The Caregiver's name, or "No Caregiver yet" for the line of Households nobody holds.</param>
/// <param name="Households">How many Households (or single Persons) they hold.</param>
/// <param name="Overdue">How many are Overdue.</param>
/// <param name="DueSoon">How many are Due soon.</param>
/// <param name="Current">How many are Current.</param>
/// <param name="IsNoCaregiver">Whether this is the line for Households with no Caregiver yet.</param>
public sealed record PrintedSummaryLine(string Name, int Households, int Overdue, int DueSoon, int Current, bool IsNoCaregiver);

/// <summary>Everything the Care sheet prints for one Team.</summary>
/// <param name="TeamId">The Team.</param>
/// <param name="TeamName">The Team's name.</param>
/// <param name="TeamType">Committee or Standing.</param>
/// <param name="Period">The label in the header: the current month and year, as the Care list shows it. It starts nothing and ends nothing.</param>
/// <param name="PrintedOn">The date printed.</param>
/// <param name="TimelineMonths">The Timeline length from Settings, which each entry's Timeline covers, ending at <paramref name="PrintedOn"/>.</param>
/// <param name="Sheets">The sheets in print order: one for a Committee Team; for a Standing Team one for each Caregiver in Team order.</param>
/// <param name="Summary">For a Standing Team with more than one Caregiver, the summary page's lines in Team order; otherwise <see langword="null"/>.</param>
/// <param name="Kinds">The Kinds for the legend, in the church's order: every Kind in use, and any retired Kind that has a mark on these sheets.</param>
public sealed record PrintedCareSheets(
    int TeamId,
    string TeamName,
    TeamType TeamType,
    string Period,
    DateOnly PrintedOn,
    int TimelineMonths,
    IReadOnlyList<PrintedSheet> Sheets,
    IReadOnlyList<PrintedSummaryLine>? Summary,
    IReadOnlyList<PrintedKind> Kinds);
