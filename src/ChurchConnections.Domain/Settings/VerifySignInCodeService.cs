using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ChurchConnections.Domain.Settings;

/// <summary>Checks a sign-in code. See <see cref="IVerifySignInCodeService"/>.</summary>
/// <param name="options">Where the church's data lives. No church is current while someone signs in, so the Service opens its own contexts.</param>
/// <param name="time">The clock.</param>
/// <param name="access">The durations and limits.</param>
/// <param name="unknownEmails">Counts wrong codes for an email with no Login, so it locks as a Login does.</param>
public sealed class VerifySignInCodeService(
    DbContextOptions<ChurchConnectionsContext> options,
    TimeProvider time,
    IOptions<AccessOptions> access,
    UnknownEmailAttempts unknownEmails) : IVerifySignInCodeService
{
    /// <inheritdoc />
    public async Task<VerifySignInCodeResult> VerifyAsync(string email, string code, CancellationToken cancellationToken = default)
    {
        var settings = access.Value;
        var wrong = new VerifySignInCodeResult(SignInCodeOutcome.WrongCode);
        if (string.IsNullOrWhiteSpace(email))
        {
            return wrong;
        }

        await using var lookup = ChurchConnectionsContext.ForChurch(options, null, null, time);
        var found = await SignInCodes.FindAsync(lookup, email, cancellationToken);
        if (found is null)
        {
            // Nothing is said that a Login with a wrong code would not say: wrong, then locked after the same number of
            // attempts for the same time.
            var address = SignInCodes.Normalize(email);
            var at = time.GetUtcNow();
            if (unknownEmails.IsLockedOut(address, at))
            {
                return new VerifySignInCodeResult(SignInCodeOutcome.TooManyAttempts);
            }

            return unknownEmails.RecordWrongCode(address, at, settings.MaxWrongCodes, settings.LockoutLength)
                ? new VerifySignInCodeResult(SignInCodeOutcome.TooManyAttempts)
                : wrong;
        }

        await using var context = ChurchConnectionsContext.ForChurch(options, found.ChurchId, found.Id, time);
        var login = await context.Logins.SingleOrDefaultAsync(l => l.Id == found.Id, cancellationToken);
        if (login is null)
        {
            return wrong;
        }

        var now = time.GetUtcNow();
        if (SignInCodes.IsLockedOut(login, now))
        {
            return new VerifySignInCodeResult(SignInCodeOutcome.TooManyAttempts);
        }

        // No code, an expired code and a wrong code all answer alike and all count toward the lockout, as an email with
        // no Login does: a different answer for a Login that has no live code would tell it exists.
        var token = await SignInCodes.TokenAsync(context, login.Id, cancellationToken);
        var typed = (code ?? string.Empty).Trim();
        var live = token?.Value is { } stored
            && SignInCodes.IssuedAt(stored) is { } issuedAt
            && now <= issuedAt + settings.CodeLifetime
            && SignInCodes.Matches(login, stored, typed, out _);
        if (!live)
        {
            if (token is not null && SignInCodes.IssuedAt(token.Value ?? string.Empty) is { } issued && now > issued + settings.CodeLifetime)
            {
                context.UserTokens.Remove(token);
            }

            login.AccessFailedCount++;
            var locked = login.AccessFailedCount >= settings.MaxWrongCodes;
            if (locked)
            {
                login.LockoutEnd = now + settings.LockoutLength;
                login.AccessFailedCount = 0;
            }

            await context.SaveChangesAsync(cancellationToken);
            return new VerifySignInCodeResult(locked ? SignInCodeOutcome.TooManyAttempts : SignInCodeOutcome.WrongCode);
        }

        context.UserTokens.Remove(token!);
        login.AccessFailedCount = 0;
        login.LockoutEnd = null;
        login.EmailConfirmed = true;
        login.LastSignedInAt = now;
        await context.SaveChangesAsync(cancellationToken);

        return new VerifySignInCodeResult(
            SignInCodeOutcome.Succeeded, login.Id, login.ChurchId, login.SecurityStamp, login.Email);
    }
}
