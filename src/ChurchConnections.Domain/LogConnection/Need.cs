using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.LogConnection;

/// <summary>
/// A one-off request for a Connection with a Person, for something not worth a Circumstance. Whether a Need is open is
/// read and never stored: it is open unless <see cref="ClosedOn"/> is set or a completed Connection that is not
/// removed was logged from it.
/// </summary>
public class Need : IChurchScoped
{
    /// <summary>The Need's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Person the Need is for.</summary>
    public int PersonId { get; set; }

    /// <summary>The Person the Need is for.</summary>
    public Person? Person { get; set; }

    /// <summary>The one Team the Need belongs to.</summary>
    public int TeamId { get; set; }

    /// <summary>The one Team the Need belongs to.</summary>
    public Team? Team { get; set; }

    /// <summary>The Need's Reason, which may be a Sensitive one.</summary>
    public int ReasonId { get; set; }

    /// <summary>The Need's Reason.</summary>
    public Reason? Reason { get; set; }

    /// <summary>A short text saying what is wanted.</summary>
    public required string Text { get; set; }

    /// <summary>The day the Need was raised.</summary>
    public DateOnly RaisedOn { get; set; }

    /// <summary>The Login that raised it.</summary>
    public int RaisedByLoginId { get; set; }

    /// <summary>The day it was closed by hand, or <see langword="null"/>.</summary>
    public DateOnly? ClosedOn { get; set; }

    /// <summary>The Login that closed it by hand. Set exactly when <see cref="ClosedOn"/> is.</summary>
    public int? ClosedByLoginId { get; set; }
}
