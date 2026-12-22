namespace ChurchConnections.Domain.Data;

/// <summary>
/// Marks an entity that holds a church's data. The context applies a global query filter on <see cref="ChurchId"/>,
/// so no query returns another church's rows, and sets it on insert (ADR 0008).
/// </summary>
/// <remarks>
/// A test walks every entity type implementing this interface and proves the filter is applied to it, so a new table
/// cannot forget it. See <see cref="ChurchConnectionsContext"/>.
/// </remarks>
public interface IChurchScoped
{
    /// <summary>The church the row belongs to. Set by the context on insert; a row for any other church is refused.</summary>
    int ChurchId { get; set; }
}
