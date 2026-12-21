namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Creates a church with the configuration a typical congregation starts with: lists, Mood anchors, Roles, field
/// privacy, a Source system, the example Teams and the example Rules. It is configuration and never people, and is the
/// same in production and development.
/// </summary>
/// <remarks>Implemented by <see cref="CreateChurchWithDefaultsProcessor"/>.</remarks>
public interface ICreateChurchWithDefaultsProcessor
{
    /// <summary>Creates the church and everything it starts with, in one transaction.</summary>
    /// <param name="name">The church's name.</param>
    /// <param name="today">The day the example Rules take effect.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The new church's identifier.</returns>
    Task<int> CreateAsync(string name, DateOnly today, CancellationToken cancellationToken = default);
}
