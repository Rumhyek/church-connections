namespace ChurchConnections.Abstractions.Settings;

/// <summary>How linking a Login to a Person ended.</summary>
public enum LinkLoginToPersonOutcome
{
    /// <summary>The Login is now linked to the Person.</summary>
    Linked = 1,

    /// <summary>The Login is linked to no Person.</summary>
    Cleared = 2,

    /// <summary>The Person is already linked to another Login. Nothing changed.</summary>
    PersonAlreadyLinked = 3,

    /// <summary>There is no such Login or Person in this church.</summary>
    NotFound = 4,
}

/// <summary>Links a Login to a Person, changes the link or clears it. Needs the permission to change Settings.</summary>
/// <remarks>Implemented in Domain by <c>LinkLoginToPersonService</c>. A Login links to at most one Person and a Person to at most one Login.</remarks>
public interface ILinkLoginToPersonService
{
    /// <summary>Sets the Person the Login belongs to.</summary>
    /// <param name="loginId">The Login.</param>
    /// <param name="personId">The Person, or <see langword="null"/> to clear the link.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>How it ended.</returns>
    /// <exception cref="NotPermittedException">The current Login may not change Settings.</exception>
    Task<LinkLoginToPersonOutcome> LinkAsync(int loginId, int? personId, CancellationToken cancellationToken = default);
}

/// <summary>A Person offered when linking a Login.</summary>
/// <param name="PersonId">The Person's identifier.</param>
/// <param name="Name">The Person's display name.</param>
/// <param name="HouseholdName">The name of the Person's Household, to tell two of the same name apart.</param>
/// <param name="IsLinkedToAnotherLogin">Whether the Person already has a Login, so cannot be chosen.</param>
public sealed record PersonToLink(int PersonId, string Name, string? HouseholdName, bool IsLinkedToAnotherLogin);

/// <summary>Searches Persons by name for linking a Login. Needs the permission to change Settings.</summary>
/// <remarks>Implemented in Domain by <c>FindPersonToLinkService</c>, with the same name search as the People page.</remarks>
public interface IFindPersonToLinkService
{
    /// <summary>Finds Persons whose name contains every word of the text.</summary>
    /// <param name="text">What was typed.</param>
    /// <param name="maximum">The most to return.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The Persons by last name then first. Empty for empty text.</returns>
    /// <exception cref="NotPermittedException">The current Login may not change Settings.</exception>
    Task<IReadOnlyList<PersonToLink>> FindAsync(string text, int maximum = 8, CancellationToken cancellationToken = default);
}
