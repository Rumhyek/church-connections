using System.Net.Mail;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ChurchConnections.Domain.Settings;

/// <summary>Invites someone. See <see cref="IInviteLoginService"/>.</summary>
/// <param name="contexts">Makes the context.</param>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="current">Says which Login is inviting.</param>
/// <param name="mail">Sends the invitation.</param>
/// <param name="time">The clock.</param>
/// <param name="settings">The application's name and sign-in address for the message.</param>
public sealed class InviteLoginService(
    IDbContextFactory<ChurchConnectionsContext> contexts,
    IAuthorizeActionProcessor authorize,
    IGetCurrentAccessProcessor current,
    ISendEmailProcessor mail,
    TimeProvider time,
    IOptions<AccessOptions> settings) : IInviteLoginService
{
    /// <inheritdoc />
    public async Task<InviteLoginResult> InviteAsync(InviteLoginRequest request, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);

        var address = (request.Email ?? string.Empty).Trim();
        // MailAddress accepts "name@example", which no mail server delivers to: the domain must have a dot inside it.
        if (!MailAddress.TryCreate(address, out var parsed) || parsed.Address != address
            || parsed.Host.Trim('.').Length != parsed.Host.Length || !parsed.Host.Contains('.'))
        {
            return new InviteLoginResult(InviteLoginOutcome.EmailNotValid);
        }

        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        // Under the church's Login lock, so a Role cannot be removed between the check that it exists and the save.
        await using var transaction = await LoginAdministration.BeginGuardedChangeAsync(context, cancellationToken);
        if (!await context.Roles.AnyAsync(r => r.Id == request.RoleId, cancellationToken))
        {
            return new InviteLoginResult(InviteLoginOutcome.RoleOrPersonNotFound);
        }

        var normalized = SignInCodes.Normalize(address);
        var existing = await context.Logins
            .IncludingDeleted()
            .SingleOrDefaultAsync(l => l.Email != null && l.Email.ToLower() == normalized, cancellationToken);
        if (existing is { IsDeleted: false })
        {
            return new InviteLoginResult(InviteLoginOutcome.EmailAlreadyHasLogin);
        }

        int? personId = request.PersonId;
        if (personId is { } given)
        {
            if (!await context.Persons.AnyAsync(p => p.Id == given, cancellationToken))
            {
                return new InviteLoginResult(InviteLoginOutcome.RoleOrPersonNotFound);
            }
        }
        else
        {
            // The Person whose email matches exactly one; none or several link nobody and the Admin may choose later.
            var matches = await context.Persons
                .Where(p => p.Email != null && p.Email.ToLower() == normalized)
                .Select(p => p.Id)
                .Take(2)
                .ToListAsync(cancellationToken);
            personId = matches.Count == 1 ? matches[0] : null;
        }

        // A Person has at most one Login: when another Login already has this Person, the new one is left unlinked.
        if (personId is { } linked && await context.Logins.AnyAsync(l => l.PersonId == linked && (existing == null || l.Id != existing.Id), cancellationToken))
        {
            personId = null;
        }

        var now = time.GetUtcNow();
        var invitedBy = (await current.RequireAsync(cancellationToken)).LoginId;
        Login login;
        if (existing is not null)
        {
            // A removed Login that is invited again comes back as itself, since its email is still its user name.
            login = existing;
            login.IsDeleted = false;
            login.EmailConfirmed = false;
            login.LastSignedInAt = null;
            login.AccessFailedCount = 0;
            login.LockoutEnd = null;
            login.SecurityStamp = Guid.NewGuid().ToString();
        }
        else
        {
            login = new Login
            {
                UserName = address,
                NormalizedUserName = address.ToUpperInvariant(),
                Email = address,
                NormalizedEmail = address.ToUpperInvariant(),
                LockoutEnabled = true,
                SecurityStamp = Guid.NewGuid().ToString(),
                ConcurrencyStamp = Guid.NewGuid().ToString(),
            };
            context.Logins.Add(login);
        }

        login.RoleId = request.RoleId;
        login.PersonId = personId;
        login.InvitedAt = now;
        login.InvitedByLoginId = invitedBy;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await mail.SendAsync(
            new EmailMessage(EmailKind.Invitation, address, settings.Value.ApplicationName, SignInAddress: settings.Value.SignInAddress),
            cancellationToken);
        return new InviteLoginResult(InviteLoginOutcome.Invited, login.Id, personId);
    }
}
