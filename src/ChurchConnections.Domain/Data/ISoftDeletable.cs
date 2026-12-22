namespace ChurchConnections.Domain.Data;

/// <summary>
/// Marks an entity that history refers to and so is never erased. The context hides rows where
/// <see cref="IsDeleted"/> is <see langword="true"/> from normal queries (ADR 0009).
/// </summary>
/// <remarks>
/// A read that shows history lifts the filter with <see cref="QueryFilterExtensions.IncludingDeleted{T}"/>.
/// </remarks>
public interface ISoftDeletable
{
    /// <summary>Whether the row has been deleted. The row is kept so records that refer to it still read as written.</summary>
    bool IsDeleted { get; set; }
}
