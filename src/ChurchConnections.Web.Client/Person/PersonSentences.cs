using System.Globalization;
using ChurchConnections.Abstractions.CareList;
using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Person;

namespace ChurchConnections.Web.Client.Person;

/// <summary>
/// The words of the Person page. The Services return facts (a state, a number of days, who is going) and these compose
/// the sentences, so the wording is in one place and matches the "Before you go: groups" prototype. Pure functions, so
/// they can be read and changed without a page.
/// </summary>
public static class PersonSentences
{
    /// <summary>A length of time in plain words: "1 day", "5 days", "3 weeks", "4 months", "2 years".</summary>
    /// <param name="days">The number of days. The sign is ignored.</param>
    /// <returns>The words.</returns>
    public static string Span(int days)
    {
        days = Math.Abs(days);
        if (days == 1)
        {
            return "1 day";
        }

        if (days < 14)
        {
            return $"{days} days";
        }

        if (days < 60)
        {
            return $"{(int)Math.Round(days / 7.0)} weeks";
        }

        var months = (int)Math.Round(days / 30.4);
        return months >= 18 ? $"{(int)Math.Round(days / 365.0)} years" : $"{months} months";
    }

    /// <summary>A date as "5 Jan", or "5 Jan 2025" when it is not in the year of today.</summary>
    /// <param name="date">The date.</param>
    /// <param name="today">Today.</param>
    /// <returns>The words.</returns>
    public static string Date(DateOnly date, DateOnly today) =>
        date.ToString(date.Year == today.Year ? "d MMM" : "d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>How long ago a day was: "today" or "3 weeks ago".</summary>
    /// <param name="date">The day.</param>
    /// <param name="today">Today.</param>
    /// <returns>The words.</returns>
    public static string Ago(DateOnly date, DateOnly today)
    {
        var days = today.DayNumber - date.DayNumber;
        return days <= 0 ? "today" : $"{Span(days)} ago";
    }

    /// <summary>The line under the name: Membership status, Household and address.</summary>
    /// <param name="page">The Person.</param>
    /// <returns>"Member · The Lindqvar household · 58 Copperbeech Road".</returns>
    public static string MetaLine(PersonDetail page) =>
        $"{page.MembershipStatus} · The {page.HouseholdName} household" + (page.Address is { } address ? $" · {address}" : "");

    /// <summary>What a Rule is, as a noun phrase: "a monthly home bound visit", or "... for the Lindqvar household".</summary>
    /// <param name="rule">The Rule's entry.</param>
    /// <param name="householdName">The Household's name, for a Household Rule.</param>
    /// <returns>The phrase.</returns>
    public static string RuleNoun(PersonRuleEntry rule, string householdName)
    {
        var name = rule.RuleName.Length == 0 ? "Connection" : rule.RuleName;
        var lower = char.ToLowerInvariant(name[0]) + name[1..];
        var noun = name.EndsWith("visit", StringComparison.OrdinalIgnoreCase) ? $"a {lower}" : lower;
        return rule.IsHousehold ? $"{noun} for the {householdName} household" : noun;
    }

    /// <summary>When a Rule's next Connection is due: "was due 3 weeks ago", "is due in 5 days", "is due today", "is not due until 14 Jan".</summary>
    /// <param name="rule">The Rule's entry.</param>
    /// <param name="today">Today.</param>
    /// <returns>The clause.</returns>
    public static string DueClause(PersonRuleEntry rule, DateOnly today) => rule.State switch
    {
        CareState.Overdue => $"was due {Span(-rule.DaysUntilDue)} ago",
        CareState.DueSoon => rule.DaysUntilDue == 0 ? "is due today" : $"is due in {Span(rule.DaysUntilDue)}",
        _ => $"is not due until {Date(rule.Due, today)}",
    };

    /// <summary>
    /// Who is going, said plainly. A Current Rule only says who goes next, if anyone, so a visit that is not due carries
    /// no plan for the Caregiver to read.
    /// </summary>
    /// <param name="rule">The Rule's entry.</param>
    /// <returns>The sentence, or an empty string.</returns>
    public static string RuleGoing(PersonRuleEntry rule)
    {
        if (rule.State != CareState.Current)
        {
            return Going(rule.Going, rule.GoingIsCaller, rule.Suggested);
        }

        return rule.Going is { } going ? (rule.GoingIsCaller ? "You go next." : $"{going.Name} goes next.") : string.Empty;
    }

    /// <summary>Who is going: "You are going.", "Rue Dunmere is going.", "No one is going yet; Rue Dunmere is suggested." or "No one is going yet."</summary>
    /// <param name="going">The Caregiver going, if any.</param>
    /// <param name="goingIsCaller">Whether it is the person reading.</param>
    /// <param name="suggested">The Caregiver suggested, if any.</param>
    /// <returns>The sentence.</returns>
    public static string Going(PersonName? going, bool goingIsCaller, PersonName? suggested)
    {
        if (going is not null)
        {
            return goingIsCaller ? "You are going." : $"{going.Name} is going.";
        }

        return suggested is not null ? $"No one is going yet; {suggested.Name} is suggested." : "No one is going yet.";
    }

    /// <summary>When a Need was raised: "raised today" or "raised 3 days ago".</summary>
    /// <param name="need">The Need.</param>
    /// <param name="today">Today.</param>
    /// <returns>The words.</returns>
    public static string Raised(PersonNeedEntry need, DateOnly today)
    {
        var days = today.DayNumber - need.RaisedOn.DayNumber;
        return days <= 0 ? "raised today" : $"raised {Span(days)} ago";
    }

    /// <summary>The words that stand for a Need: its text, or when its text is withheld the Reason's neutral label.</summary>
    /// <param name="need">The Need.</param>
    /// <returns>The words.</returns>
    public static string NeedWords(PersonNeedEntry need) => need.Text ?? $"A {need.Reason?.Label ?? Abstractions.Settings.LabelledItem.NeutralLabel}";

    /// <summary>The words that stand for a Need an Assignment is for: its text, or when its text is withheld the Reason's neutral label.</summary>
    /// <param name="assignment">The Assignment.</param>
    /// <returns>The words.</returns>
    public static string NeedWords(PersonAssignmentEntry assignment) =>
        assignment.NeedText ?? $"A {assignment.NeedReason?.Label ?? Abstractions.Settings.LabelledItem.NeutralLabel}";

    /// <summary>The review date beside a Circumstance chip: "review 5 Jan" or "up for review 5 Jan". Empty for an ongoing one.</summary>
    /// <param name="circumstance">The Circumstance.</param>
    /// <param name="today">Today.</param>
    /// <returns>The words, or <see langword="null"/>.</returns>
    public static string? Review(PersonCircumstanceEntry circumstance, DateOnly today) => circumstance.ReviewDate is { } review
        ? (circumstance.UpForReview ? $"up for review {Date(review, today)}" : $"review {Date(review, today)}")
        : null;

    /// <summary>The Preference as a sentence for the briefing, or <see langword="null"/> for none.</summary>
    /// <param name="preference">The Preference.</param>
    /// <returns>"Prefers a familiar Caregiver." and its kin.</returns>
    public static string? PreferenceSentence(PersonPreferenceEntry? preference) => preference?.Kind switch
    {
        PreferenceKind.FamiliarCaregiver => "Prefers a familiar Caregiver.",
        PreferenceKind.DifferentPeople => "Prefers different people each time.",
        PreferenceKind.NamedCaregiver => preference.NamedCaregiver is { } named ? $"Prefers {named.Name} as Caregiver." : "Prefers a named Caregiver.",
        _ => null,
    };

    /// <summary>The Preference's answer on its group line: "Familiar Caregiver", "Named Caregiver: Rue Dunmere" or "No preference".</summary>
    /// <param name="preference">The Preference.</param>
    /// <returns>The answer.</returns>
    public static string PreferenceAnswer(PersonPreferenceEntry? preference) => preference?.Kind switch
    {
        PreferenceKind.FamiliarCaregiver => "Familiar Caregiver",
        PreferenceKind.DifferentPeople => "Different people",
        PreferenceKind.NamedCaregiver => preference.NamedCaregiver is { } named ? $"Named Caregiver: {named.Name}" : "Named Caregiver",
        _ => "No preference",
    };

    /// <summary>
    /// The address Directions opens: a search on OpenStreetMap, which needs no account or key. Only the Household's
    /// address is sent. This is the one place the map service is named, because it is undecided (a privacy choice).
    /// </summary>
    /// <param name="address">The Household's address.</param>
    /// <returns>The address of the map.</returns>
    public static string DirectionsAddress(string address) => $"https://www.openstreetmap.org/search?query={Uri.EscapeDataString(address)}";

    /// <summary>The address of Log a Connection with this Person already chosen as the Visitee.</summary>
    /// <param name="personId">The Person.</param>
    /// <returns>The address.</returns>
    public static string LogAddress(int personId) => $"/log?person={personId}";
}
