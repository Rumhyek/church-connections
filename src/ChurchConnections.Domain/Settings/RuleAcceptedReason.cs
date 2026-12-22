using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Settings;

/// <summary>Join row: a Reason a Rule accepts. Changing the set is audited as a change to the <see cref="Rule"/>, under <c>AcceptedReasonIds</c>.</summary>
public class RuleAcceptedReason : IChurchScoped, IAuditedJoinRow
{
    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Rule.</summary>
    public int RuleId { get; set; }

    /// <summary>The Rule.</summary>
    public Rule? Rule { get; set; }

    /// <summary>The Reason.</summary>
    public int ReasonId { get; set; }

    /// <summary>The Reason.</summary>
    public Reason? Reason { get; set; }

    Type IAuditedJoinRow.OwnerType => typeof(Rule);

    int IAuditedJoinRow.OwnerId => RuleId;

    string IAuditedJoinRow.SetName => "AcceptedReasonIds";

    int IAuditedJoinRow.MemberId => ReasonId;
}
