namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// The one way a Service refuses a call the current Login may not make, including a call with no Login at all. The
/// host turns it into a plain "you may not do this" page. A component never needs to catch it: it checks
/// <see cref="Shell.CurrentUser"/> first and does not offer what is not permitted.
/// </summary>
public sealed class NotPermittedException : Exception
{
    /// <summary>Creates the exception with the default message.</summary>
    public NotPermittedException()
        : base("You may not do this.")
    {
    }

    /// <summary>Creates the exception with a message for the log. The person is shown a plain page, not this text.</summary>
    /// <param name="message">What was refused, for the log.</param>
    public NotPermittedException(string message)
        : base(message)
    {
    }
}
