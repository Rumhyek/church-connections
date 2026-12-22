namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// What saving a draft would do, worked out from today's Membership statuses and Circumstances, with nothing saved.
/// Names are Persons' full names; a Household is named "the [Name] household".
/// </summary>
/// <param name="Sentence">The draft's sentence in parts.</param>
/// <param name="CoverCount">How many Persons or Households the draft covers, in its Unit.</param>
/// <param name="PersonCount">How many Persons are in the covered Households, for a Household Rule; for a Person Rule the same as <paramref name="CoverCount"/>.</param>
/// <param name="SavedCoverCount">What the saved Rule covers now, or <see langword="null"/> for a Rule not saved yet.</param>
/// <param name="CoveredNames">Everyone the draft covers, in name order. The page shows six and "and N more".</param>
/// <param name="WouldBecomeUncovered">Persons covered by some Rule today and by none after the change.</param>
/// <param name="WouldBecomeCovered">Persons Uncovered today and covered after the change.</param>
/// <param name="UncoveredAfter">Everyone Uncovered across all Rules after the change.</param>
/// <param name="Problems">What must be fixed before the draft can be saved. Empty when it can.</param>
public sealed record RulePreview(
    RuleSentence Sentence,
    int CoverCount,
    int PersonCount,
    int? SavedCoverCount,
    IReadOnlyList<string> CoveredNames,
    IReadOnlyList<string> WouldBecomeUncovered,
    IReadOnlyList<string> WouldBecomeCovered,
    IReadOnlyList<string> UncoveredAfter,
    IReadOnlyList<string> Problems);

/// <summary>What retiring a saved Rule would do.</summary>
/// <param name="Name">The Rule's short name.</param>
/// <param name="TeamName">The Team whose Care list the Rule stops putting anyone on.</param>
/// <param name="WouldBecomeUncovered">Persons no other Rule covers, who would become Uncovered.</param>
public sealed record RuleRetirePreview(string Name, string TeamName, IReadOnlyList<string> WouldBecomeUncovered);
