using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ChurchConnections.Domain.Settings;

/// <summary>Sends a sign-in code. See <see cref="IRequestSignInCodeService"/>.</summary>
/// <param name="options">Where the church's data lives. No church is current while someone signs in, so the Service opens its own contexts.</param>
/// <param name="time">The clock.</param>
/// <param name="mail">Sends the message.</param>
/// <param name="access">The durations and limits.</param>
public sealed class RequestSignInCodeService(
    DbContextOptions<ChurchConnectionsContext> options,
    TimeProvider time,
    ISendEmailProcessor mail,
    IOptions<AccessOptions> access) : IRequestSignInCodeService
{
    /// <inheritdoc />
    public async Task<RequestSignInCodeResult> RequestAsync(string email, CancellationToken cancellationToken = default)
    {
        var settings = access.Value;
        var result = new RequestSignInCodeResult((int)settings.CodeLifetime.TotalMinutes, (int)settings.ResendWait.TotalSeconds);
        if (string.IsNullOrWhiteSpace(email))
        {
            return result;
        }

        await using var lookup = ChurchConnectionsContext.ForChurch(options, null, null, time);
        var found = await SignInCodes.FindAsync(lookup, email, cancellationToken);
        if (found is null)
        {
            return result;
        }

        await using var context = ChurchConnectionsContext.ForChurch(options, found.ChurchId, found.Id, time);
        var login = await context.Logins.SingleOrDefaultAsync(l => l.Id == found.Id, cancellationToken);
        if (login is null)
        {
            return result;
        }

        var now = time.GetUtcNow();
        if (SignInCodes.IsLockedOut(login, now))
        {
            return result;
        }

        var token = await SignInCodes.TokenAsync(context, login.Id, cancellationToken);
        if (token?.Value is { } stored
            && SignInCodes.IssuedAt(stored) is { } issuedAt
            && now < issuedAt + settings.ResendWait)
        {
            return result;
        }

        var code = SignInCodes.NewCode();
        var sealedCode = SignInCodes.Seal(login, now, code);
        if (token is null)
        {
            context.UserTokens.Add(new IdentityUserToken<int>
            {
                UserId = login.Id, LoginProvider = SignInCodes.Provider, Name = SignInCodes.TokenName, Value = sealedCode,
            });
        }
        else
        {
            token.Value = sealedCode;
        }

        await context.SaveChangesAsync(cancellationToken);
        await mail.SendAsync(
            new EmailMessage(EmailKind.SignInCode, login.Email!, settings.ApplicationName, code, settings.CodeLifetime),
            cancellationToken);
        return result;
    }
}
