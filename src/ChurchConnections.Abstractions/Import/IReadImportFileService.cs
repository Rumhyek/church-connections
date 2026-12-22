namespace ChurchConnections.Abstractions.Import;

/// <summary>
/// Takes the uploaded file and holds it as a pending Import. Admin only. The held file is the whole directory: it is
/// kept in memory only, until it is confirmed, abandoned (<see cref="IAbandonImportService"/>) or too old, and is never logged.
/// </summary>
/// <remarks>Implemented in Domain by <c>ReadImportFileService</c>.</remarks>
public interface IReadImportFileService
{
    /// <summary>Reads the file's columns and applies the remembered mapping to them.</summary>
    /// <param name="fileName">The file's name as the Admin chose it.</param>
    /// <param name="content">The file's bytes.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The columns with their targets, or a <see cref="ImportFileRead.Problem"/> when the file is not a CSV, is empty, or has no header row.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is not an Admin.</exception>
    Task<ImportFileRead> ReadAsync(string fileName, byte[] content, CancellationToken cancellationToken = default);
}
