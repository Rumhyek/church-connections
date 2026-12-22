using System.Security.Cryptography;
using System.Text;
using ChurchConnections.Domain.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// The shared mechanics of the 6-digit sign-in code, used by <see cref="RequestSignInCodeService"/> and
/// <see cref="VerifySignInCodeService"/>. A code is kept in Identity's own token table, hashed with the Login's security
/// stamp as the key, with the time it was issued, so it is never stored in plain form, works once, and dies when the
/// Login is removed.
/// </summary>
internal static class SignInCodes
{
    /// <summary>The token provider name Identity's token table records the code under.</summary>
    public const string Provider = "ChurchConnections";

    /// <summary>The token name.</summary>
    public const string TokenName = "SignInCode";

    /// <summary>Makes a random 6-digit code.</summary>
    public static string NewCode() =>
        RandomNumberGenerator.GetInt32(0, (int)Math.Pow(10, AccessOptions.CodeLength)).ToString($"D{AccessOptions.CodeLength}");

    /// <summary>Makes the value stored for a code.</summary>
    public static string Seal(Login login, DateTimeOffset issuedAt, string code) =>
        $"{issuedAt.ToUnixTimeSeconds()}:{Hash(login, issuedAt.ToUnixTimeSeconds(), code)}";

    /// <summary>Whether the code matches a stored value, and when the value was issued.</summary>
    public static bool Matches(Login login, string stored, string code, out DateTimeOffset issuedAt)
    {
        issuedAt = default;
        var parts = stored.Split(':', 2);
        if (parts.Length != 2 || !long.TryParse(parts[0], out var seconds))
        {
            return false;
        }

        issuedAt = DateTimeOffset.FromUnixTimeSeconds(seconds);
        var expected = Encoding.UTF8.GetBytes(parts[1]);
        var actual = Encoding.UTF8.GetBytes(Hash(login, seconds, code));
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    /// <summary>When a stored value was issued, or <see langword="null"/> if it cannot be read.</summary>
    public static DateTimeOffset? IssuedAt(string stored) =>
        long.TryParse(stored.Split(':', 2)[0], out var seconds) ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;

    /// <summary>Normalizes an email the way a sign-in compares it.</summary>
    public static string Normalize(string email) => email.Trim().ToLowerInvariant();

    /// <summary>
    /// Finds the one Login, in any church, that has the email and is not removed. A person types an email before there is
    /// a church to scope to, so the email names the church. More than one match (the same email in two churches) is
    /// ambiguous and finds nobody.
    /// </summary>
    public static async Task<Login?> FindAsync(ChurchConnectionsContext context, string email, CancellationToken cancellationToken)
    {
        var normalized = Normalize(email);
        var matches = await context.Logins
            .AcrossChurches("Sign-in begins before there is a church: the email names the Login, and so the church.")
            .Where(l => l.Email != null && l.Email.ToLower() == normalized)
            .Take(2)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        return matches.Count == 1 ? matches[0] : null;
    }

    /// <summary>Gets the stored code of a Login.</summary>
    public static Task<IdentityUserToken<int>?> TokenAsync(ChurchConnectionsContext context, int loginId, CancellationToken cancellationToken) =>
        context.UserTokens.SingleOrDefaultAsync(
            t => t.UserId == loginId && t.LoginProvider == Provider && t.Name == TokenName, cancellationToken);

    /// <summary>Whether the Login is locked out at the time.</summary>
    public static bool IsLockedOut(Login login, DateTimeOffset now) => login.LockoutEnd is { } end && end > now;

    private static string Hash(Login login, long issuedAtSeconds, string code)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(login.SecurityStamp ?? string.Empty));
        return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{login.Id}:{issuedAtSeconds}:{code}")));
    }
}
