namespace ChurchConnections.Abstractions.MyVisits;

/// <summary>
/// Gets a Standing Team's My visits page: each Caregiver's Households in one ranked list. Requires the See Care lists
/// permission. Privacy is applied inside Domain: a Sensitive Circumstance or Reason the caller cannot see comes back as
/// its neutral label. Whose list a row is on is decided by Standing assignments alone. Implemented in Domain by
/// <c>GetMyVisitsService</c>.
/// </summary>
public interface IGetMyVisitsService
{
    /// <summary>Gets the page.</summary>
    /// <param name="teamId">The Standing Team.</param>
    /// <param name="caregiverId">
    /// A Caregiver of the Team whose list is to be the main list. Honored only for the Team's Coordinator and Admins; for
    /// anyone else it is ignored and the ordinary page returned.
    /// </param>
    /// <param name="keepRowKeys">
    /// Keys of rows the page already holds. A kept Need that a completed Connection has since closed is returned, marked
    /// logged today, when that Connection was made today, so a row just logged stays where it was. Pass
    /// <see langword="null"/> on the first read.
    /// </param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ArgumentException">The Team is not one of the church's Standing Teams.</exception>
    /// <exception cref="Settings.NotPermittedException">The caller may not see Care lists.</exception>
    Task<TeamVisits> GetAsync(int teamId, int? caregiverId = null, IReadOnlyCollection<string>? keepRowKeys = null, CancellationToken cancellationToken = default);
}
