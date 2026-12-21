using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;

namespace ChurchConnections.Domain.Settings;

/// <summary>Join row: a Circumstance type a Rule covers. Changing the set is audited as a change to the <see cref="Rule"/>, under <c>CoveredCircumstanceTypeIds</c>.</summary>
public class RuleCoveredCircumstanceType : IChurchScoped, IAuditedJoinRow
{
    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Rule.</summary>
    public int RuleId { get; set; }

    /// <summary>The Rule.</summary>
    public Rule? Rule { get; set; }

    /// <summary>The CircumstanceType.</summary>
    public int CircumstanceTypeId { get; set; }

    /// <summary>The CircumstanceType.</summary>
    public CircumstanceType? CircumstanceType { get; set; }

    Type IAuditedJoinRow.OwnerType => typeof(Rule);

    int IAuditedJoinRow.OwnerId => RuleId;

    string IAuditedJoinRow.SetName => "CoveredCircumstanceTypeIds";

    int IAuditedJoinRow.MemberId => CircumstanceTypeId;
}
