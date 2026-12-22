namespace ChurchConnections.Abstractions.Import;

/// <summary>Applies an Import. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>ConfirmImportService</c>.</remarks>
public interface IConfirmImportService
{
    /// <summary>
    /// Applies the Import in one transaction: it all happens or none of it does. It works from the held file and the directory
    /// as it is at this moment, not from the preview the page was shown. It adds new Persons and their Households, updates
    /// changed Persons, flags those no longer present, creates new Custom fields, remembers the mapping, records the Import,
    /// and discards the held file.
    /// </summary>
    /// <param name="request">The held file and the mapping.</param>
    /// <param name="cancellationToken">Cancels the Import.</param>
    /// <returns>The Import as recorded.</returns>
    /// <exception cref="InvalidImportException">The held file has expired, or the preview would show a problem, an unusable row or a status text not placed.</exception>
    /// <exception cref="Settings.NotPermittedException">The caller is not an Admin.</exception>
    Task<PastImport> ConfirmAsync(ImportRequest request, CancellationToken cancellationToken = default);
}
