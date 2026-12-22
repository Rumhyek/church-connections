namespace ChurchConnections.Abstractions.Import;

/// <summary>
/// The Import was refused: the held file has expired or never existed, or the preview showed a problem that must be fixed
/// first. The message is plain words the page may show.
/// </summary>
/// <param name="message">What is wrong and what to do.</param>
public sealed class InvalidImportException(string message) : Exception(message);
