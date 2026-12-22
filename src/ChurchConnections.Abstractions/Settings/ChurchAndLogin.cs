namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// Who is calling: the church whose rows may be read and written, and the Login to record on audit entries. Carries
/// identity only. What the Login may do is worked out inside Domain at each call, from the Role, the Teams and the
/// Connections as they are now.
/// </summary>
/// <param name="ChurchId">The current church, or <see langword="null"/> when there is none, in which case every church-scoped query returns nothing and every write is refused.</param>
/// <param name="LoginId">The signed-in Login, or <see langword="null"/> when there is none.</param>
public sealed record ChurchAndLogin(int? ChurchId, int? LoginId)
{
    /// <summary>No church and no Login.</summary>
    public static ChurchAndLogin None { get; } = new(null, null);
}
