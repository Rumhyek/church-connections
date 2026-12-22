using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Sends nothing: writes the recipient and the code to the application log, so a developer can sign in without an email
/// account. It refuses to exist in production, where a sign-in code in a log would be a leak.
/// </summary>
public sealed class DevelopmentSendEmailProcessor : ISendEmailProcessor
{
    private readonly ILogger<DevelopmentSendEmailProcessor> logger;

    /// <summary>Creates the processor.</summary>
    /// <param name="logger">Where the code is written.</param>
    /// <param name="environment">The hosting environment.</param>
    /// <exception cref="InvalidOperationException">The environment is production.</exception>
    public DevelopmentSendEmailProcessor(ILogger<DevelopmentSendEmailProcessor> logger, IHostEnvironment environment)
    {
        if (environment.IsProduction())
        {
            throw new InvalidOperationException(
                "The development email implementation writes sign-in codes to the log and must not be used in production. Register a real implementation of ISendEmailProcessor.");
        }

        this.logger = logger;
    }

    /// <inheritdoc />
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (message.Kind == EmailKind.SignInCode)
        {
            logger.LogWarning(
                "Development email, not sent. Sign-in code for {Recipient}: {Code} (lasts {Minutes} minutes).",
                message.To, message.Code, message.CodeLifetime?.TotalMinutes);
        }
        else
        {
            logger.LogWarning(
                "Development email, not sent. Invitation to {Recipient}: sign in at {Address}.",
                message.To, message.SignInAddress ?? "the application");
        }

        return Task.CompletedTask;
    }
}
