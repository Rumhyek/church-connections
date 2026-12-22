namespace ChurchConnections.Abstractions.CareList;

/// <summary>
/// Gets a Committee Team's Care list. Requires the See Care lists permission. Privacy is applied inside Domain: a
/// Sensitive Circumstance or Reason the caller cannot see comes back as its neutral label. Implemented in Domain by
/// <c>GetCareListService</c>.
/// </summary>
public interface IGetCareListService
{
    /// <summary>Gets the Care list.</summary>
    /// <param name="teamId">The Committee Team.</param>
    /// <param name="keepRowKeys">
    /// Keys of rows the page already holds. A kept row that a completed Connection has since made Current, or whose Need
    /// has since been closed by one, is returned if that Connection was made today, so the page can say "Logged today"
    /// and keep its agenda stable. Pass <see langword="null"/> on the first read.
    /// </param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The Care list.</returns>
    /// <exception cref="ArgumentException">The Team is not one of the church's Committee Teams.</exception>
    /// <exception cref="Settings.NotPermittedException">The caller may not see Care lists.</exception>
    Task<CommitteeCareList> GetAsync(int teamId, IReadOnlyCollection<string>? keepRowKeys = null, CancellationToken cancellationToken = default);
}
