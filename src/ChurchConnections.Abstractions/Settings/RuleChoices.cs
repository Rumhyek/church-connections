namespace ChurchConnections.Abstractions.Settings;

/// <summary>One thing the editor offers for a part of the sentence.</summary>
/// <param name="Id">The identifier to put in the <see cref="RuleDraft"/>.</param>
/// <param name="Name">The name shown.</param>
/// <param name="IsSensitive">Whether it is marked Sensitive, so the Admin knows its word is shown as a neutral label to others.</param>
public sealed record RuleChoice(int Id, string Name, bool IsSensitive);

/// <summary>One Continuity the editor offers, with its wording in the sentence.</summary>
/// <param name="Value">The Continuity.</param>
/// <param name="Wording">How it reads in the sentence, for example "a small set of Caregivers".</param>
public sealed record ContinuityChoice(Continuity Value, string Wording);

/// <summary>One Interval the editor offers, with its wording in the sentence.</summary>
/// <param name="Days">The Interval in days.</param>
/// <param name="Wording">How it reads in the sentence, for example "every month".</param>
public sealed record IntervalChoice(int Days, string Wording);

/// <summary>Everything the editor offers: what each part of the sentence can be.</summary>
/// <param name="MembershipStatuses">The Membership statuses, in the church's order.</param>
/// <param name="CircumstanceTypes">The Circumstance types, each with its Sensitive mark.</param>
/// <param name="Kinds">The Kinds.</param>
/// <param name="Reasons">The Reasons, each with its Sensitive mark.</param>
/// <param name="Teams">The Teams.</param>
/// <param name="Continuities">The four Continuity values with their wording.</param>
/// <param name="Intervals">The Intervals.</param>
public sealed record RuleChoices(
    IReadOnlyList<RuleChoice> MembershipStatuses,
    IReadOnlyList<RuleChoice> CircumstanceTypes,
    IReadOnlyList<RuleChoice> Kinds,
    IReadOnlyList<RuleChoice> Reasons,
    IReadOnlyList<RuleChoice> Teams,
    IReadOnlyList<ContinuityChoice> Continuities,
    IReadOnlyList<IntervalChoice> Intervals);
