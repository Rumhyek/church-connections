namespace ChurchConnections.Abstractions.Import;

/// <summary>Gets where the Import section stands. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>GetImportOverviewService</c>.</remarks>
public interface IGetImportOverviewService
{
    /// <summary>Gets the standing state.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The Source system, the last Import and its age, the reminder, and every Import.</returns>
    /// <exception cref="Settings.NotPermittedException">The caller is not an Admin.</exception>
    Task<ImportOverview> GetAsync(CancellationToken cancellationToken = default);
}
