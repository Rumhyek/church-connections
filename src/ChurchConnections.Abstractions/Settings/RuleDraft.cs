namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// A Rule as the editor holds it: every part of its sentence, by identifier. The editor changes a copy and sends it to
/// <see cref="IPreviewRuleService"/> as it changes and to <see cref="ISaveRuleService"/> to keep it.
/// </summary>
/// <param name="Id">The Rule's identifier, or <see langword="null"/> for a Rule not saved yet.</param>
/// <param name="Name">The short name that tells Rules apart in lists and in Insights.</param>
/// <param name="TeamId">The Team the Rule is for.</param>
/// <param name="Unit">Whether each one covered is a Person or a Household.</param>
/// <param name="MembershipStatusIds">The Membership statuses covered.</param>
/// <param name="CircumstanceTypeIds">The Circumstance types covered. None means everyone with a covered Membership status.</param>
/// <param name="KindIds">The Kinds the Rule accepts.</param>
/// <param name="ReasonIds">The Reasons the Rule accepts. None means a Connection of any Reason counts.</param>
/// <param name="Continuity">Who should go.</param>
/// <param name="IntervalDays">How often a Connection is expected, in days.</param>
public sealed record RuleDraft(
    int? Id,
    string Name,
    int TeamId,
    Unit Unit,
    IReadOnlyList<int> MembershipStatusIds,
    IReadOnlyList<int> CircumstanceTypeIds,
    IReadOnlyList<int> KindIds,
    IReadOnlyList<int> ReasonIds,
    Continuity Continuity,
    int IntervalDays);
