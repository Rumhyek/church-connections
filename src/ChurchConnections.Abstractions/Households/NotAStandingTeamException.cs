namespace ChurchConnections.Abstractions.Households;

/// <summary>
/// The Team a Households Service was asked about is not one of the church's Standing Teams: it is a Committee Team, or it
/// does not exist. Only a Standing Team has Standing assignments to give out. The page says so in a plain sentence and
/// links back to the Team. It is not about who is asking; that is <see cref="Settings.NotPermittedException"/>.
/// </summary>
/// <param name="message">What was asked, for the log.</param>
public sealed class NotAStandingTeamException(string message) : InvalidOperationException(message);
