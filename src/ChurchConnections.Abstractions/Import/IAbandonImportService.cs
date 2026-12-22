namespace ChurchConnections.Abstractions.Import;

/// <summary>Discards a held file the Admin will not use, so the directory it holds is not kept. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>AbandonImportService</c>.</remarks>
public interface IAbandonImportService
{
    /// <summary>Discards the held file. Naming one that is already gone is not an error.</summary>
    /// <param name="pendingImportId">The held file, from <see cref="ImportFileRead.PendingImportId"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when it is discarded.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is not an Admin.</exception>
    Task AbandonAsync(string pendingImportId, CancellationToken cancellationToken = default);
}
