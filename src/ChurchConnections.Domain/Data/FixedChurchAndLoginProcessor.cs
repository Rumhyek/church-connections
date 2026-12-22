using ChurchConnections.Abstractions.Settings;
namespace ChurchConnections.Domain.Data;

/// <summary>
/// An <see cref="IGetCurrentChurchAndLoginProcessor"/> that always answers the same church and Login. Used by the
/// development host, by tests, and by Processors that must act for a church other than the signed-in one.
/// </summary>
/// <param name="current">The answer to give.</param>
public sealed class FixedChurchAndLoginProcessor(ChurchAndLogin current) : IGetCurrentChurchAndLoginProcessor
{
    /// <summary>Creates a processor for one church and, optionally, one Login.</summary>
    /// <param name="churchId">The church.</param>
    /// <param name="loginId">The Login, if any.</param>
    public FixedChurchAndLoginProcessor(int? churchId, int? loginId = null)
        : this(new ChurchAndLogin(churchId, loginId))
    {
    }

    /// <inheritdoc />
    public ChurchAndLogin Get() => current;
}
