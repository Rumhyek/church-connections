namespace ChurchConnections.Abstractions.People;

/// <summary>
/// Gets the People page's list of Households, narrowed by search and chips. Open to every signed-in Role. Everything
/// is applied inside Domain: the filtering, the order, the states (from the rules module, so they agree with the Care
/// list and the Person page) and privacy. A Sensitive Circumstance the caller may not see comes back as its neutral
/// label and cannot be filtered on. Implemented in Domain by <c>GetPeopleListService</c>; the chip counts come from
/// <see cref="IGetPeopleFiltersService"/>.
/// </summary>
public interface IGetPeopleListService
{
    /// <summary>Gets the list.</summary>
    /// <param name="query">The search, the pressed chips and the page size.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The counts and the Households to show.</returns>
    /// <exception cref="Settings.NotPermittedException">
    /// There is no current Login; or the query asks for Flagged by Import and the caller is not an Admin; or it asks for a
    /// Circumstance type the caller may not see in full.
    /// </exception>
    Task<PeopleList> GetAsync(PeopleListQuery query, CancellationToken cancellationToken = default);
}
