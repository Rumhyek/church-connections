using System.Security.Claims;
using ChurchConnections.Abstractions.Settings;
using Microsoft.AspNetCore.Authentication;

namespace ChurchConnections.Web.Access;

/// <summary>
/// What the sign-in cookie carries, and how it is made and read. The cookie names who (the Login and its church) and the
/// security stamp it was issued under; it carries no Role and no permission, because those are read from the database
/// at each call so a change in Settings applies at once.
/// </summary>
public static class SessionClaims
{
    /// <summary>The authentication scheme of the long-lived device session.</summary>
    public const string Scheme = "ChurchConnections.Session";

    /// <summary>The claim holding the Login's church.</summary>
    public const string ChurchId = "church_id";

    /// <summary>The claim holding the security stamp the session was issued under.</summary>
    public const string SessionStamp = "session_stamp";

    /// <summary>The authentication property recording when the session was last checked against the Login.</summary>
    public const string ValidatedAt = "validated_at";

    /// <summary>Makes the principal for a Login that has just proved itself with a code.</summary>
    /// <param name="result">The successful verification.</param>
    /// <returns>The principal to sign in.</returns>
    public static ClaimsPrincipal CreatePrincipal(VerifySignInCodeResult result)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, result.LoginId!.Value.ToString()),
            new Claim(ClaimTypes.Name, result.DisplayName ?? string.Empty),
            new Claim(ChurchId, result.ChurchId!.Value.ToString()),
            new Claim(SessionStamp, result.SessionStamp ?? string.Empty),
        ], Scheme);
        return new ClaimsPrincipal(identity);
    }

    /// <summary>Reads the church and Login out of a principal.</summary>
    /// <param name="user">The principal, which may be anonymous.</param>
    /// <returns>The church and Login, or <see cref="ChurchAndLogin.None"/>.</returns>
    public static ChurchAndLogin Read(ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated == true
            && int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var loginId)
            && int.TryParse(user.FindFirstValue(ChurchId), out var churchId))
        {
            return new ChurchAndLogin(churchId, loginId);
        }

        return ChurchAndLogin.None;
    }

    /// <summary>The properties of the sign-in: a persistent cookie that lasts the session lifetime from now.</summary>
    /// <param name="lifetime">How long the device stays signed in.</param>
    /// <param name="now">The time of the sign-in.</param>
    /// <returns>The properties.</returns>
    public static AuthenticationProperties CreateProperties(TimeSpan lifetime, DateTimeOffset now) =>
        new()
        {
            IsPersistent = true,
            IssuedUtc = now,
            ExpiresUtc = now + lifetime,
            Items = { [ValidatedAt] = now.ToUnixTimeSeconds().ToString() },
        };
}
