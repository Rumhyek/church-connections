namespace ChurchConnections.Abstractions.Home;

/// <summary>
/// Gets Home: what is waiting on the signed-in user. One read, no arguments, and it changes nothing. Who the user is,
/// which Teams they are a Caregiver on or coordinate, and what they may see are all decided inside Domain, so the
/// part a user should not have is absent from the result and not empty.
/// </summary>
/// <remarks>
/// Implemented by <c>GetHomeService</c> in Domain. Drawn by <c>HomeView</c> in the Web.Client project. The Home page
/// needs no permission beyond being signed in.
/// </remarks>
public interface IGetHomeService
{
    /// <summary>Gets Home for the signed-in user.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The greeting and the parts the user has.</returns>
    /// <exception cref="Settings.NotPermittedException">Nobody is signed in.</exception>
    Task<HomeOverview> GetAsync(CancellationToken cancellationToken = default);
}
