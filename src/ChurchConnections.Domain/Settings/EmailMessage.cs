namespace ChurchConnections.Domain.Settings;

/// <summary>The two messages the application sends.</summary>
public enum EmailKind
{
    /// <summary>A sign-in code.</summary>
    SignInCode = 1,

    /// <summary>An invitation: tells the person they may sign in and how.</summary>
    Invitation = 2,
}

/// <summary>
/// A message to send. It holds the application's name and, for a sign-in code, the code and how long it lasts, and
/// nothing about any Person.
/// </summary>
/// <param name="Kind">Which message.</param>
/// <param name="To">The address to send to.</param>
/// <param name="ApplicationName">What to call the application.</param>
/// <param name="Code">The 6-digit code, for a <see cref="EmailKind.SignInCode"/>.</param>
/// <param name="CodeLifetime">How long the code lasts, for a <see cref="EmailKind.SignInCode"/>.</param>
/// <param name="SignInAddress">Where to sign in, for an <see cref="EmailKind.Invitation"/>, if configured.</param>
public sealed record EmailMessage(
    EmailKind Kind,
    string To,
    string ApplicationName,
    string? Code = null,
    TimeSpan? CodeLifetime = null,
    string? SignInAddress = null);
