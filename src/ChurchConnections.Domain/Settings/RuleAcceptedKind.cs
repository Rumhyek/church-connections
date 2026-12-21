using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Settings;

/// <summary>Join row: a Kind a Rule accepts. Changing the set is audited as a change to the <see cref="Rule"/>, under <c>AcceptedKindIds</c>.</summary>
public class RuleAcceptedKind : IChurchScoped, IAuditedJoinRow
{
    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Rule.</summary>
    public int RuleId { get; set; }

    /// <summary>The Rule.</summary>
    public Rule? Rule { get; set; }

    /// <summary>The Kind.</summary>
    public int KindId { get; set; }

    /// <summary>The Kind.</summary>
    public Kind? Kind { get; set; }

    Type IAuditedJoinRow.OwnerType => typeof(Rule);

    int IAuditedJoinRow.OwnerId => RuleId;

    string IAuditedJoinRow.SetName => "AcceptedKindIds";

    int IAuditedJoinRow.MemberId => KindId;
}
