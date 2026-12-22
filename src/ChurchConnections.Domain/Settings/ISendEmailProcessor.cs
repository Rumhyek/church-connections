namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Sends one <see cref="EmailMessage"/> to an address. The only door out of the application to email, so choosing a
/// provider later changes one implementation and nothing else.
/// </summary>
/// <remarks>Only <see cref="DevelopmentSendEmailProcessor"/> is built. The provider is not chosen (architecture.md, "Not yet decided").</remarks>
public interface ISendEmailProcessor
{
    /// <summary>Sends the message.</summary>
    /// <param name="message">What to send.</param>
    /// <param name="cancellationToken">Cancels the send.</param>
    /// <returns>A task that completes when the message has been handed to the provider.</returns>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
