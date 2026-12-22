using ChurchConnections.Domain.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;

namespace ChurchConnections.Web.Access;

/// <summary>
/// Checks the sign-in cookie against the Login at the validation interval, and rejects it once the Login is removed or
/// its security stamp has changed. Between checks the cookie is trusted, which is what bounds how quickly a removal reaches
/// every device.
/// </summary>
public static class SessionValidation
{
    /// <summary>Validates the principal of a cookie that has just been read.</summary>
    /// <param name="context">The cookie's validation context.</param>
    /// <returns>A task that completes when the cookie has been accepted or rejected.</returns>
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var options = context.HttpContext.RequestServices.GetRequiredService<IOptions<AccessOptions>>().Value;
        var time = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>();
        var now = time.GetUtcNow();

        if (context.Properties.Items.TryGetValue(SessionClaims.ValidatedAt, out var text)
            && long.TryParse(text, out var seconds)
            && now - DateTimeOffset.FromUnixTimeSeconds(seconds) < options.SessionValidationInterval)
        {
            return;
        }

        var who = SessionClaims.Read(context.Principal);
        var validator = context.HttpContext.RequestServices.GetRequiredService<IValidateLoginSessionProcessor>();
        var valid = who is { ChurchId: { } churchId, LoginId: { } loginId }
            && await validator.IsValidAsync(
                churchId, loginId, context.Principal?.FindFirst(SessionClaims.SessionStamp)?.Value, context.HttpContext.RequestAborted);

        if (!valid)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(SessionClaims.Scheme);
            return;
        }

        context.Properties.Items[SessionClaims.ValidatedAt] = now.ToUnixTimeSeconds().ToString();
        context.ShouldRenew = true;
    }
}
