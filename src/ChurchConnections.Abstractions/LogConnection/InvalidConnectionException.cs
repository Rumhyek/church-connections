namespace ChurchConnections.Abstractions.LogConnection;

/// <summary>
/// A Connection that cannot be saved as asked: no Visitee, Visitees from two Households, a date in the future, a Team the
/// Caregiver is not on, or something that does not exist. It is not about who is asking; that is
/// <see cref="Settings.NotPermittedException"/>.
/// </summary>
/// <remarks>The form stops most of these before they are sent. They are still refused in Domain, because a component is never the control.</remarks>
public sealed class InvalidConnectionException(string message) : Exception(message);
