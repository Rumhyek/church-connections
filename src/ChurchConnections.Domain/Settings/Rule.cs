using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// One sentence stating the care the church intends: these Persons or Households should receive this Kind from this
/// Continuity in this Team every Interval. Stored as the parts of the sentence so it can be shown and edited as one.
/// Audited. Retiring a Rule sets <see cref="IsDeleted"/>; a retired Rule is kept so the past it governed can be explained.
/// </summary>
public class Rule : IChurchScoped, ISoftDeletable, IAuditedRecord
{
    /// <summary>The Rule's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Rule's name.</summary>
    public required string Name { get; set; }

    /// <summary>The Team the Rule is for.</summary>
    public int TeamId { get; set; }

    /// <summary>The Team the Rule is for.</summary>
    public Team? Team { get; set; }

    /// <summary>Whether the Rule targets Persons or Households. Mirrored by a lookup table; see <see cref="Unit"/>.</summary>
    public Unit Unit { get; set; }

    /// <summary>Who should go. Mirrored by a lookup table; see <see cref="Continuity"/>.</summary>
    public Continuity Continuity { get; set; }

    /// <summary>How often a Connection is expected, in days. A month is 30 and a year 365.</summary>
    public int IntervalDays { get; set; }

    /// <summary>
    /// The day the Rule took effect. With a Circumstance's start date and a Person's Membership status date it is one
    /// of the three dates ADR 0011 requires: the day a Rule began covering someone is the latest of them.
    /// </summary>
    public DateOnly TookEffectOn { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }

    /// <summary>The Kinds the Rule accepts. At least one.</summary>
    public List<RuleAcceptedKind> AcceptedKinds { get; set; } = [];

    /// <summary>The Reasons the Rule accepts. None means any Reason.</summary>
    public List<RuleAcceptedReason> AcceptedReasons { get; set; } = [];

    /// <summary>The Membership statuses the Rule covers. At least one.</summary>
    public List<RuleCoveredMembershipStatus> CoveredMembershipStatuses { get; set; } = [];

    /// <summary>The Circumstance types the Rule covers. None means everyone with a covered Membership status.</summary>
    public List<RuleCoveredCircumstanceType> CoveredCircumstanceTypes { get; set; } = [];
}
