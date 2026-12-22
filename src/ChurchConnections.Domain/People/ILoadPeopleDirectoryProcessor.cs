namespace ChurchConnections.Domain.People;

/// <summary>
/// Loads the current church's directory for the People Services, applying the caller's privacy, and asks the rules module
/// for every state, so the People list and its chip counts are worked out from the same facts. Implemented by
/// <see cref="LoadPeopleDirectoryProcessor"/>.
/// </summary>
public interface ILoadPeopleDirectoryProcessor
{
    /// <summary>Loads the directory for the current Login.</summary>
    /// <param name="searchText">What was typed in the search field, or <see langword="null"/>. Matched by <see cref="PersonNameSearch"/>.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The directory.</returns>
    /// <exception cref="Abstractions.Settings.NotPermittedException">There is no current Login.</exception>
    Task<PeopleDirectory> LoadAsync(string? searchText = null, CancellationToken cancellationToken = default);
}
