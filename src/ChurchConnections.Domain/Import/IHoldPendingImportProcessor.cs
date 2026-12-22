namespace ChurchConnections.Domain.Import;

/// <summary>An uploaded file waiting for the Admin to preview and confirm it.</summary>
/// <param name="ChurchId">The church whose Admin uploaded it. Nobody else may use it.</param>
/// <param name="FileName">The file's name.</param>
/// <param name="Table">The file read into rows. It holds the whole directory.</param>
public sealed record PendingImport(int ChurchId, string FileName, CsvTable Table);

/// <summary>
/// Keeps an uploaded file between "Upload the file" and "Bring in the changes". It is held in memory only, never written
/// to the database or a log, discarded when it is confirmed or abandoned, and dropped after
/// <see cref="HoldPendingImportProcessor.HeldFor"/> if nobody comes back for it.
/// </summary>
/// <remarks>Registered as a singleton by <see cref="Settings.SettingsServiceCollectionExtensions.AddChurchConnectionsSettings"/>, since a scoped Service must find what an earlier call held. Implemented by <see cref="HoldPendingImportProcessor"/>.</remarks>
public interface IHoldPendingImportProcessor
{
    /// <summary>Holds a file.</summary>
    /// <param name="pending">The file and the church it belongs to.</param>
    /// <returns>The identifier to name it by in later calls.</returns>
    string Hold(PendingImport pending);

    /// <summary>Finds a held file and gives it another <see cref="HoldPendingImportProcessor.HeldFor"/>.</summary>
    /// <param name="churchId">The church asking.</param>
    /// <param name="id">The identifier <see cref="Hold"/> returned.</param>
    /// <returns>The file, or <see langword="null"/> when it is gone, expired, or belongs to another church.</returns>
    PendingImport? Find(int churchId, string id);

    /// <summary>Discards a held file. Naming one that is gone, or another church's, does nothing.</summary>
    /// <param name="churchId">The church asking.</param>
    /// <param name="id">The identifier <see cref="Hold"/> returned.</param>
    void Release(int churchId, string id);
}
