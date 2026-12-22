namespace ChurchConnections.Abstractions.People;

/// <summary>
/// Gets what the People page's chips need: the attention counts and each More filters group with its counts. Open to every
/// signed-in Role; Flagged by Import is counted for an Admin and absent for everyone else. Implemented in Domain by
/// <c>GetPeopleFiltersService</c>, which counts with the same rules as <see cref="IGetPeopleListService"/> so the number
/// on a chip is the number of Persons the chip lists.
/// </summary>
public interface IGetPeopleFiltersService
{
    /// <summary>Gets the chips' counts.</summary>
    /// <param name="includeInactive">
    /// Whether inactive Persons are included. While <see langword="false"/> the counts cover active Persons only and the
    /// inactive Membership statuses are not offered.
    /// </param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The counts.</returns>
    /// <exception cref="Settings.NotPermittedException">There is no current Login.</exception>
    Task<PeopleFilters> GetAsync(bool includeInactive, CancellationToken cancellationToken = default);
}
