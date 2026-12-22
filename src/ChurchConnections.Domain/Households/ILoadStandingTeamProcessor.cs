namespace ChurchConnections.Domain.Households;

/// <summary>
/// Loads a Standing Team for the Households Services, after asking whether the caller may act for it. Every Households
/// Service starts here, so the question and the Team type are checked the same way everywhere. Implemented by
/// <see cref="LoadStandingTeamProcessor"/>.
/// </summary>
public interface ILoadStandingTeamProcessor
{
    /// <summary>Checks the caller and loads the Team.</summary>
    /// <param name="teamId">The Team.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The Team.</returns>
    /// <exception cref="Abstractions.Settings.NotPermittedException">The caller is neither the Team's Coordinator nor an Admin.</exception>
    /// <exception cref="Abstractions.Households.NotAStandingTeamException">The Team is a Committee Team, or does not exist.</exception>
    Task<StandingTeam> LoadAsync(int teamId, CancellationToken cancellationToken = default);
}
