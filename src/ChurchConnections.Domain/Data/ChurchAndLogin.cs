namespace ChurchConnections.Domain.Data;

/// <summary>
/// Who the context is working for: the church whose rows it may read and write, and the Login to record on audit
/// entries.
/// </summary>
/// <param name="ChurchId">The current church, or <see langword="null"/> when there is none, in which case every church-scoped query returns nothing and every write is refused.</param>
/// <param name="LoginId">The signed-in Login, or <see langword="null"/> when there is none.</param>
public sealed record ChurchAndLogin(int? ChurchId, int? LoginId)
{
    /// <summary>No church and no Login.</summary>
    public static ChurchAndLogin None { get; } = new(null, null);
}
