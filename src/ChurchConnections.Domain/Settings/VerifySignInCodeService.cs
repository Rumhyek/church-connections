using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ChurchConnections.Domain.Settings;

/// <summary>Checks a sign-in code. See <see cref="IVerifySignInCodeService"/>.</summary>
/// <param name="options">Where the church's data lives. No church is current while someone signs in, so the Service opens its own contexts.</param>
/// <param name="time">The clock.</param>
/// <param name="access">The durations and limits.</param>
public sealed class VerifySignInCodeService(
    DbContextOptions<ChurchConnectionsContext> options,
    TimeProvider time,
    IOptions<AccessOptions> access) : IVerifySignInCodeService
{
    /// <inheritdoc />
    public async Task<VerifySignInCodeResult> VerifyAsync(string email, string code, CancellationToken cancellationToken = default)
    {
        var settings = access.Value;
        var wrong = new VerifySignInCodeResult(SignInCodeOutcome.WrongCode);
        var expired = new VerifySignInCodeResult(SignInCodeOutcome.ExpiredCode);
        if (string.IsNullOrWhiteSpace(email))
        {
            return wrong;
        }

        await using var lookup = ChurchConnectionsContext.ForChurch(options, null, null, time);
        var found = await SignInCodes.FindAsync(lookup, email, cancellationToken);
        if (found is null)
        {
            // An email with no Login answers as a wrong code, so a wrong guess for a known email looks the same.
            return wrong;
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

        var token = await SignInCodes.TokenAsync(context, login.Id, cancellationToken);
        if (token?.Value is not { } stored || SignInCodes.IssuedAt(stored) is not { } issuedAt)
        {
            return expired;
        }

        if (now > issuedAt + settings.CodeLifetime)
        {
            context.UserTokens.Remove(token);
            await context.SaveChangesAsync(cancellationToken);
            return expired;
        }

        var typed = (code ?? string.Empty).Trim();
        if (!SignInCodes.Matches(login, stored, typed, out _))
        {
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

        context.UserTokens.Remove(token);
        login.AccessFailedCount = 0;
        login.LockoutEnd = null;
        login.EmailConfirmed = true;
        login.LastSignedInAt = now;
        await context.SaveChangesAsync(cancellationToken);

        return new VerifySignInCodeResult(
            SignInCodeOutcome.Succeeded, login.Id, login.ChurchId, login.SecurityStamp, login.Email);
    }
}
