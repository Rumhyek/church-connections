namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Reads who the current Login is and what it holds: Role, permissions, linked Person and Teams. Read afresh at each
/// call and never cached across calls, so a change made in Settings applies at the next call.
/// </summary>
/// <remarks>
/// The input is <see cref="Abstractions.Settings.IGetCurrentChurchAndLoginProcessor"/>, which the host implements from
/// the session. Implemented by <see cref="GetCurrentAccessProcessor"/>.
/// </remarks>
public interface IGetCurrentAccessProcessor
{
    /// <summary>Gets the current Login's access.</summary>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The access, or <see langword="null"/> when there is no current Login, it is removed, or it is not in the current church.</returns>
    Task<CurrentAccess?> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the current Login's access, or refuses.</summary>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The access.</returns>
    /// <exception cref="Abstractions.Settings.NotPermittedException">There is no current Login.</exception>
    Task<CurrentAccess> RequireAsync(CancellationToken cancellationToken = default);
}
