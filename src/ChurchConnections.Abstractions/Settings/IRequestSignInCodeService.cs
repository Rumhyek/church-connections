namespace ChurchConnections.Abstractions.Settings;

/// <summary>What a request for a sign-in code answers. It is the same whether or not the email has a Login.</summary>
/// <param name="CodeLifetimeMinutes">How long a code lasts, for the page to say.</param>
/// <param name="ResendWaitSeconds">How long before another code may be asked for, for the page to say.</param>
public sealed record RequestSignInCodeResult(int CodeLifetimeMinutes, int ResendWaitSeconds);

/// <summary>Sends a 6-digit sign-in code to the email of a Login.</summary>
/// <remarks>Implemented in Domain by <c>RequestSignInCodeService</c>. Anonymous: it is called before anyone is signed in.</remarks>
public interface IRequestSignInCodeService
{
    /// <summary>
    /// If a Login that is not removed has this email, generates a code and emails it. Returns the same result in every
    /// case, so the caller cannot tell whether the email is known. Sends nothing again within the resend wait.
    /// </summary>
    /// <param name="email">The email typed on the sign-in page. Case does not matter.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The same result for every email.</returns>
    Task<RequestSignInCodeResult> RequestAsync(string email, CancellationToken cancellationToken = default);
}
