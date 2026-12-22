namespace ChurchConnections.Abstractions.Import;

/// <summary>Gets the Import's age and flag count for Home and the Settings list.</summary>
/// <remarks>Implemented in Domain by <c>GetImportStatusService</c>.</remarks>
public interface IGetImportStatusService
{
    /// <summary>Gets the status.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The status for an Admin; <see langword="null"/> for anyone else, whether or not they coordinate a Team, because Import is the Admin's job and this is not refused as an error.</returns>
    Task<ImportStatus?> GetAsync(CancellationToken cancellationToken = default);
}
