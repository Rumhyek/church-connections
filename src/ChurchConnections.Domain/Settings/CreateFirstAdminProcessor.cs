using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>How the first-Admin step ended.</summary>
public enum FirstAdminOutcome
{
    /// <summary>An Admin Login was created.</summary>
    Created = 1,

    /// <summary>The church already has a Login, so nothing was created.</summary>
    AlreadyHasLogin = 2,

    /// <summary>No email is configured, so nothing was created.</summary>
    NoEmailConfigured = 3,
}

/// <summary>
/// Creates the first Admin Login of a church from the email in the deployment's configuration, when the church has no
/// Login, so the first sign-in is possible without editing the database by hand. Run as an explicit step beside
/// migrations, never at application start.
/// </summary>
/// <remarks>Implemented by <see cref="CreateFirstAdminProcessor"/>; run by the host's <c>create-first-admin</c> command.</remarks>
public interface ICreateFirstAdminProcessor
{
    /// <summary>Creates the Admin Login if the church has none.</summary>
    /// <param name="churchId">The church.</param>
    /// <param name="email">The first Admin's email, or <see langword="null"/> when none is configured.</param>
    /// <param name="cancellationToken">Cancels the step.</param>
    /// <returns>What happened.</returns>
    Task<FirstAdminOutcome> CreateAsync(int churchId, string? email, CancellationToken cancellationToken = default);
}

/// <summary>Creates the first Admin. See <see cref="ICreateFirstAdminProcessor"/>.</summary>
/// <param name="options">Where the data lives. The step works for the church it is given, and no church is signed in.</param>
/// <param name="time">The clock.</param>
public sealed class CreateFirstAdminProcessor(DbContextOptions<ChurchConnectionsContext> options, TimeProvider time) : ICreateFirstAdminProcessor
{
    /// <inheritdoc />
    public async Task<FirstAdminOutcome> CreateAsync(int churchId, string? email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return FirstAdminOutcome.NoEmailConfigured;
        }

        await using var context = ChurchConnectionsContext.ForChurch(options, churchId, null, time);
        if (await context.Logins.AnyAsync(cancellationToken))
        {
            return FirstAdminOutcome.AlreadyHasLogin;
        }

        var address = email.Trim();
        var normalized = SignInCodes.Normalize(address);
        var adminRoleId = await context.Roles.Where(r => r.BuiltIn == BuiltInRole.Admin).Select(r => r.Id).SingleAsync(cancellationToken);
        var removed = await context.Logins.IncludingDeleted()
            .SingleOrDefaultAsync(l => l.Email != null && l.Email.ToLower() == normalized, cancellationToken);
        var now = time.GetUtcNow();
        if (removed is not null)
        {
            removed.IsDeleted = false;
            removed.RoleId = adminRoleId;
            removed.InvitedAt = now;
            removed.SecurityStamp = Guid.NewGuid().ToString();
        }
        else
        {
            context.Logins.Add(new Login
            {
                UserName = address,
                NormalizedUserName = address.ToUpperInvariant(),
                Email = address,
                NormalizedEmail = address.ToUpperInvariant(),
                LockoutEnabled = true,
                RoleId = adminRoleId,
                InvitedAt = now,
                SecurityStamp = Guid.NewGuid().ToString(),
                ConcurrencyStamp = Guid.NewGuid().ToString(),
            });
        }

        await context.SaveChangesAsync(cancellationToken);
        return FirstAdminOutcome.Created;
    }
}
