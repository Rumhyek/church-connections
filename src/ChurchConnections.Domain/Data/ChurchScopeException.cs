namespace ChurchConnections.Domain.Data;

/// <summary>Thrown when a save would write a row for a church other than the current one, or for no church at all.</summary>
public sealed class ChurchScopeException(string message) : InvalidOperationException(message);
