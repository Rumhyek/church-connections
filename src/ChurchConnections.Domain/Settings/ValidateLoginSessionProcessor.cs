using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Says whether a session the host is holding (a cookie, or an open Interactive Server circuit) still belongs to a Login
/// that exists. The host calls it at the validation interval, so removing a Login ends its sessions promptly.
/// </summary>
/// <remarks>Implemented by <see cref="ValidateLoginSessionProcessor"/>. Used by the host, not by components.</remarks>
public interface IValidateLoginSessionProcessor
{
    /// <summary>Checks the session.</summary>
    /// <param name="churchId">The church the session recorded.</param>
    /// <param name="loginId">The Login the session recorded.</param>
    /// <param name="sessionStamp">The security stamp the session recorded.</param>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns><see langword="true"/> if the Login is not removed and its stamp is unchanged.</returns>
    Task<bool> IsValidAsync(int churchId, int loginId, string? sessionStamp, CancellationToken cancellationToken = default);
}

/// <summary>Checks a session against the Login. See <see cref="IValidateLoginSessionProcessor"/>.</summary>
/// <param name="options">Where the data lives. The session names its own church.</param>
/// <param name="time">The clock.</param>
public sealed class ValidateLoginSessionProcessor(DbContextOptions<ChurchConnectionsContext> options, TimeProvider time) : IValidateLoginSessionProcessor
{
    /// <inheritdoc />
    public async Task<bool> IsValidAsync(int churchId, int loginId, string? sessionStamp, CancellationToken cancellationToken = default)
    {
        await using var context = ChurchConnectionsContext.ForChurch(options, churchId, loginId, time);
        var stamp = await context.Logins
            .Where(l => l.Id == loginId)
            .Select(l => l.SecurityStamp)
            .SingleOrDefaultAsync(cancellationToken);
        return stamp is not null && stamp == sessionStamp;
    }
}
