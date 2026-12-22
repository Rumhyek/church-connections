using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>
/// One deliberate pastoral contact between a Caregiver and one or more Visitees, recorded as structured facts.
/// Audited. A removed Connection is kept and hidden (<see cref="IsDeleted"/>), so a mistake can be undone.
/// </summary>
public class Connection : IChurchScoped, ISoftDeletable, IAuditedRecord
{
    /// <summary>The Connection's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The day it happened.</summary>
    public DateOnly Date { get; set; }

    /// <summary>The Caregiver, a Person.</summary>
    public int CaregiverId { get; set; }

    /// <summary>The Caregiver, a Person.</summary>
    public Person? Caregiver { get; set; }

    /// <summary>How it was made.</summary>
    public int KindId { get; set; }

    /// <summary>How it was made.</summary>
    public Kind? Kind { get; set; }

    /// <summary>Why it was made.</summary>
    public int ReasonId { get; set; }

    /// <summary>Why it was made.</summary>
    public Reason? Reason { get; set; }

    /// <summary>What came of it. Only a completed Connection counts toward a Rule. Mirrored by a lookup table; see <see cref="Outcome"/>.</summary>
    public Outcome Outcome { get; set; }

    /// <summary>
    /// The Team it was made for. It comes from the Rule or Need it satisfies, or is chosen by the person logging. It
    /// is what "that Team's Connections" means, and plays no part in whether a Connection counts toward a Rule.
    /// </summary>
    public int TeamId { get; set; }

    /// <summary>The Team it was made for.</summary>
    public Team? Team { get; set; }

    /// <summary>The Mood face (1 to 5) at the start, or <see langword="null"/>.</summary>
    public int? ArrivalFace { get; set; }

    /// <summary>The Mood face (1 to 5) at the end, or <see langword="null"/>.</summary>
    public int? DepartureFace { get; set; }

    /// <summary>Whether the Caregiver entered Mood personally, as opposed to a Coordinator entering it from a report.</summary>
    public bool MoodEnteredByCaregiver { get; set; } = true;

    /// <summary>An optional note. Empty while the church has notes off.</summary>
    public string? Note { get; set; }

    /// <summary>
    /// The Need it was logged from, or <see langword="null"/>. Together with <see cref="TeamId"/> it is a foreign key
    /// to the Need's identifier and Team, so a Connection logged from a Need carries that Need's Team.
    /// </summary>
    public int? NeedId { get; set; }

    /// <summary>The Need it was logged from.</summary>
    public Need? Need { get; set; }

    /// <summary>
    /// The Rule of the Care list row it was logged from, or <see langword="null"/>. It says only that the Team was taken
    /// from the Rule, so a correction keeps that Team; it plays no part in whether the Connection counts toward a Rule.
    /// </summary>
    public int? RuleId { get; set; }

    /// <summary>The Rule it was logged from.</summary>
    public Rule? Rule { get; set; }

    /// <summary>The Login that logged it.</summary>
    public int LoggedByLoginId { get; set; }

    /// <summary>When it was logged.</summary>
    public DateTimeOffset LoggedAt { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }

    /// <summary>The Persons who received it. At least one.</summary>
    public List<ConnectionVisitee> Visitees { get; set; } = [];
}
