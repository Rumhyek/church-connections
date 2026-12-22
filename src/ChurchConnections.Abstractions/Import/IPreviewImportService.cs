namespace ChurchConnections.Abstractions.Import;

/// <summary>Says what an Import would do, and writes nothing. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>PreviewImportService</c>.</remarks>
public interface IPreviewImportService
{
    /// <summary>Compares the held file, read through the mapping, with the directory as it is now.</summary>
    /// <param name="request">The held file and the mapping as the Admin left it.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The new, changed and no-longer-present Persons, and anything that stops the Import.</returns>
    /// <exception cref="InvalidImportException">The held file has expired.</exception>
    /// <exception cref="Settings.NotPermittedException">The caller is not an Admin.</exception>
    Task<ImportPreview> PreviewAsync(ImportRequest request, CancellationToken cancellationToken = default);
}
