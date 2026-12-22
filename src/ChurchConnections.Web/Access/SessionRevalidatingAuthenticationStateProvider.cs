using ChurchConnections.Domain.Settings;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.Extensions.Options;

namespace ChurchConnections.Web.Access;

/// <summary>
/// Keeps an open Interactive Server circuit honest. Every validation interval it asks whether the Login still exists
/// with the stamp the session was issued under, and when it does not, the circuit's user becomes anonymous. The
/// cookie is checked at the same interval (see <see cref="SessionValidation"/>), so removing a Login ends both.
/// </summary>
/// <remarks>
/// The Services also refuse a removed Login at every call, so the interval bounds how long an open page keeps showing
/// what it already drew, not how long data can be read.
/// </remarks>
public sealed class SessionRevalidatingAuthenticationStateProvider(
    ILoggerFactory loggerFactory,
    IServiceScopeFactory scopeFactory,
    IOptions<AccessOptions> options) : RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
    /// <inheritdoc />
    protected override TimeSpan RevalidationInterval => options.Value.SessionValidationInterval;

    /// <inheritdoc />
    protected override async Task<bool> ValidateAuthenticationStateAsync(AuthenticationState authenticationState, CancellationToken cancellationToken)
    {
        var who = SessionClaims.Read(authenticationState.User);
        if (who.ChurchId is not { } churchId || who.LoginId is not { } loginId)
        {
            return false;
        }

        // A new scope: the circuit's own scope is the one this provider lives in.
        await using var scope = scopeFactory.CreateAsyncScope();
        var validator = scope.ServiceProvider.GetRequiredService<IValidateLoginSessionProcessor>();
        return await validator.IsValidAsync(
            churchId, loginId, authenticationState.User.FindFirst(SessionClaims.SessionStamp)?.Value, cancellationToken);
    }
}
