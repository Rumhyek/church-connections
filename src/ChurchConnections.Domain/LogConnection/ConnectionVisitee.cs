using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>Join row: a Person who received a <see cref="Connection"/>. Changing the set is audited as a change to the Connection, under <c>VisiteeIds</c>.</summary>
public class ConnectionVisitee : IChurchScoped, IAuditedJoinRow
{
    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Connection.</summary>
    public int ConnectionId { get; set; }

    /// <summary>The Connection.</summary>
    public Connection? Connection { get; set; }

    /// <summary>The Visitee.</summary>
    public int PersonId { get; set; }

    /// <summary>The Visitee.</summary>
    public Person? Person { get; set; }

    Type IAuditedJoinRow.OwnerType => typeof(Connection);

    int IAuditedJoinRow.OwnerId => ConnectionId;

    string IAuditedJoinRow.SetName => "VisiteeIds";

    int IAuditedJoinRow.MemberId => PersonId;
}
