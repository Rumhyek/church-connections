namespace ChurchConnections.Domain.Data;

/// <summary>
/// Says which church and which Login the <see cref="ChurchConnectionsContext"/> is working for. The host supplies the
/// implementation: a fixed development church until sign-in exists, then the signed-in Login. Tests supply their own.
/// </summary>
/// <remarks>
/// Synchronous because the context reads it while a query is built, where nothing can be awaited. It is the one
/// interface of this kind that the host implements; see <see cref="ChurchAndLogin"/>.
/// </remarks>
public interface IGetCurrentChurchAndLoginProcessor
{
    /// <summary>Gets the church and the Login for the current request.</summary>
    /// <returns>The church and Login, with <see langword="null"/> for either that is not known.</returns>
    ChurchAndLogin Get();
}
