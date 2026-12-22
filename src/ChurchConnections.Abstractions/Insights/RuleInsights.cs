namespace ChurchConnections.Abstractions.Insights;

/// <summary>
/// One group of Connections Insights compares. It never carries a Caregiver's or a Person's identifier or name: the
/// page cannot show what the Service does not return (ADR 0005).
/// </summary>
/// <param name="Pattern">Which group.</param>
/// <param name="Label">The group's name in words, for example "Same Caregiver" or "A little late".</param>
/// <param name="ConnectionCount">How many Connections with Mood the group rests on. Always returned, so a group below the minimum can still show its count.</param>
/// <param name="HasEnough">Whether <paramref name="ConnectionCount"/> meets the church's minimum. A group without enough has no Lift and no trend.</param>
/// <param name="Lift">The mean of Departure face minus Arrival face, or <see langword="null"/> when there is not enough.</param>
/// <param name="ArrivalByMonth">The mean Arrival face in each month of <see cref="RuleInsights.Months"/>, with <see langword="null"/> for a month with no Connections in the group, or <see langword="null"/> altogether when there is not enough.</param>
public sealed record InsightGroup(
    InsightsPattern Pattern,
    string Label,
    int ConnectionCount,
    bool HasEnough,
    double? Lift,
    IReadOnlyList<double?>? ArrivalByMonth);

/// <summary>One month on the Arrival trend and Coverage charts.</summary>
/// <param name="Start">The first day of the month.</param>
/// <param name="Label">A short name for the axis, for example "Dec".</param>
public sealed record InsightsMonth(DateOnly Start, string Label);

/// <summary>
/// What Coverage shows for one month, drawn from the counts saved that month. Either figure is <see langword="null"/>
/// when nothing was saved, and the chart leaves a gap.
/// </summary>
/// <param name="Start">The first day of the month.</param>
/// <param name="PercentCurrent">Of the Persons or Households the Rule covered, the whole percent that were Current. Absent when no count was saved or the Rule covered no one.</param>
/// <param name="UncoveredCount">How many Persons no Rule covered, church-wide. Absent when no count was saved.</param>
public sealed record CoverageMonth(DateOnly Start, int? PercentCurrent, int? UncoveredCount);

/// <summary>The low and high ends of the scale both Lift charts share, in faces.</summary>
/// <param name="Low">Zero, or the lowest Lift rounded down to a half face.</param>
/// <param name="High">At least 1.5, or the highest Lift rounded up to a half face.</param>
public sealed record LiftScale(double Low, double High);

/// <summary>
/// Everything the Insights page draws for one Rule. The groups are what actually happened, not what the Rule asks for.
/// The Fine tuning values are returned for the "How to read this" card's wording, so the page never states a number of
/// its own.
/// </summary>
/// <param name="RuleId">The Rule.</param>
/// <param name="ShortName">The Rule's short name.</param>
/// <param name="Sentence">The Rule's sentence.</param>
/// <param name="TeamName">The Rule's Team.</param>
/// <param name="AskedPattern">The Continuity pattern the Rule asks for, marked "This Rule", or <see langword="null"/> for a Rule whose Continuity is "any".</param>
/// <param name="MinimumCount">The Fine tuning minimum of Connections with Mood behind a comparison (20 by default).</param>
/// <param name="LateBandPercent">The Fine tuning share of an Interval that is "a little late" (50 by default), as a whole percent.</param>
/// <param name="ContinuityWindow">The Fine tuning number of last Connections Continuity is judged over (3).</param>
/// <param name="AnchorPhrases">The church's five Mood anchor phrases, face 1 first.</param>
/// <param name="Months">The months across the church's Timeline length, oldest first, ending with the current month.</param>
/// <param name="Continuity">Same Caregiver, small set, rotating.</param>
/// <param name="Interval">On time, a little late, very late.</param>
/// <param name="LiftScale">The scale both Lift charts share.</param>
/// <param name="ContinuityLiftFinding">The sentence under the Continuity Lift chart.</param>
/// <param name="ContinuityTrendFinding">The sentence under the Continuity Arrival trend chart.</param>
/// <param name="IntervalLiftFinding">The sentence under the Interval Lift chart.</param>
/// <param name="IntervalTrendFinding">The sentence under the Interval Arrival trend chart.</param>
/// <param name="Coverage">One entry for each of <paramref name="Months"/>.</param>
/// <param name="CoveragePercentFinding">The sentence under the percent Current chart.</param>
/// <param name="CoverageUncoveredFinding">The sentence under the Uncovered chart.</param>
public sealed record RuleInsights(
    int RuleId,
    string ShortName,
    string Sentence,
    string TeamName,
    InsightsPattern? AskedPattern,
    int MinimumCount,
    int LateBandPercent,
    int ContinuityWindow,
    IReadOnlyList<string> AnchorPhrases,
    IReadOnlyList<InsightsMonth> Months,
    IReadOnlyList<InsightGroup> Continuity,
    IReadOnlyList<InsightGroup> Interval,
    LiftScale LiftScale,
    string ContinuityLiftFinding,
    string ContinuityTrendFinding,
    string IntervalLiftFinding,
    string IntervalTrendFinding,
    IReadOnlyList<CoverageMonth> Coverage,
    string CoveragePercentFinding,
    string CoverageUncoveredFinding);
