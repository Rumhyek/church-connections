using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;

namespace ChurchConnections.Domain.Settings;

/// <summary>Join row: a Membership status a Rule covers. Changing the set is audited as a change to the <see cref="Rule"/>, under <c>CoveredMembershipStatusIds</c>.</summary>
public class RuleCoveredMembershipStatus : IChurchScoped, IAuditedJoinRow
{
    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Rule.</summary>
    public int RuleId { get; set; }

    /// <summary>The Rule.</summary>
    public Rule? Rule { get; set; }

    /// <summary>The MembershipStatus.</summary>
    public int MembershipStatusId { get; set; }

    /// <summary>The MembershipStatus.</summary>
    public MembershipStatus? MembershipStatus { get; set; }

    Type IAuditedJoinRow.OwnerType => typeof(Rule);

    int IAuditedJoinRow.OwnerId => RuleId;

    string IAuditedJoinRow.SetName => "CoveredMembershipStatusIds";

    int IAuditedJoinRow.MemberId => MembershipStatusId;
}
