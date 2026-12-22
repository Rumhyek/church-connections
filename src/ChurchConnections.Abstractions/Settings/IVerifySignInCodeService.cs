namespace ChurchConnections.Abstractions.Settings;

/// <summary>How a check of a sign-in code ended.</summary>
public enum SignInCodeOutcome
{
    /// <summary>The code was right. The host signs the Login in.</summary>
    Succeeded = 1,

    /// <summary>
    /// The code did not work: it was wrong, it was older than its lifetime, it was already used, or none was asked for.
    /// All four answer alike, and so does an email with no Login, so the answer never says whether a Login exists. The
    /// person may try again or ask for a new code.
    /// </summary>
    WrongCode = 2,

    /// <summary>Too many wrong codes. Sign-in for the Login is locked for a while, even for the right code.</summary>
    TooManyAttempts = 4,
}

/// <summary>The answer to a check of a sign-in code.</summary>
/// <param name="Outcome">How it ended.</param>
/// <param name="LoginId">The Login's identifier, on success.</param>
/// <param name="ChurchId">The Login's church, on success, for the host to record in the session.</param>
/// <param name="SessionStamp">The Login's security stamp, on success. The host stores it in the session, and the session stops being valid when the Login is removed.</param>
/// <param name="DisplayName">What to call the Login in the session, on success.</param>
public sealed record VerifySignInCodeResult(
    SignInCodeOutcome Outcome,
    int? LoginId = null,
    int? ChurchId = null,
    string? SessionStamp = null,
    string? DisplayName = null);

/// <summary>Checks a sign-in code and uses it up.</summary>
/// <remarks>Implemented in Domain by <c>VerifySignInCodeService</c>. Anonymous: it is called before anyone is signed in.</remarks>
public interface IVerifySignInCodeService
{
    /// <summary>
    /// Checks the code for the email. A wrong code counts toward lockout. A right code is used up and records the sign-in time.
    /// </summary>
    /// <param name="email">The email the code was sent to. Case does not matter.</param>
    /// <param name="code">The 6 digits typed.</param>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns>Success with the Login, or the failure the page words.</returns>
    Task<VerifySignInCodeResult> VerifyAsync(string email, string code, CancellationToken cancellationToken = default);
}
