using ChurchConnections.Abstractions.Shell;

namespace ChurchConnections.Domain.Settings;

/// <summary>Says who the current Login is. See <see cref="IGetCurrentUserService"/>.</summary>
/// <param name="access">Reads the Login's Role, Person and Teams.</param>
public sealed class GetCurrentUserService(IGetCurrentAccessProcessor access) : IGetCurrentUserService
{
    /// <inheritdoc />
    public async Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default)
    {
        var now = await access.RequireAsync(cancellationToken);
        return now.ToUser();
    }
}
