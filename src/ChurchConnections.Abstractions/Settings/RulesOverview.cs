namespace ChurchConnections.Abstractions.Settings;

/// <summary>One Rule in the Rules list.</summary>
/// <param name="Id">The Rule's identifier.</param>
/// <param name="Name">The short name.</param>
/// <param name="Sentence">The Rule's sentence.</param>
/// <param name="Unit">Whether the Rule covers Persons or Households.</param>
/// <param name="CoverCount">How many Persons or Households it covers today, in its Unit.</param>
public sealed record RuleListItem(int Id, string Name, RuleSentence Sentence, Unit Unit, int CoverCount);

/// <summary>A Team and the Rules in use for it. A Team with none is still listed.</summary>
/// <param name="TeamId">The Team.</param>
/// <param name="TeamName">The Team's name.</param>
/// <param name="Rules">Its Rules in use.</param>
public sealed record TeamRules(int TeamId, string TeamName, IReadOnlyList<RuleListItem> Rules);

/// <summary>A retired Rule, which can be brought back.</summary>
/// <param name="Id">The Rule's identifier.</param>
/// <param name="Name">The short name.</param>
/// <param name="Sentence">The Rule's sentence.</param>
public sealed record RetiredRuleItem(int Id, string Name, RuleSentence Sentence);

/// <summary>Everything the Rules section lists.</summary>
/// <param name="Teams">Every Team, in the church's order, with its Rules.</param>
/// <param name="UncoveredNames">The Persons no Rule covers, in name order.</param>
/// <param name="RuleCount">How many Rules are in use.</param>
/// <param name="TeamsWithRulesCount">How many Teams have at least one Rule in use.</param>
/// <param name="Retired">The retired Rules.</param>
public sealed record RulesOverview(
    IReadOnlyList<TeamRules> Teams,
    IReadOnlyList<string> UncoveredNames,
    int RuleCount,
    int TeamsWithRulesCount,
    IReadOnlyList<RetiredRuleItem> Retired);

/// <summary>How saving a Rule ended.</summary>
/// <param name="RuleId">The saved Rule's identifier, or <see langword="null"/> when nothing was saved.</param>
/// <param name="Problems">Why nothing was saved, in plain words. Empty when it was saved.</param>
public sealed record SaveRuleResult(int? RuleId, IReadOnlyList<string> Problems);
