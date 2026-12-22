namespace ChurchConnections.Abstractions.Settings;

/// <summary>What an Admin asks for when inviting someone.</summary>
/// <param name="Email">The email address the person signs in with.</param>
/// <param name="RoleId">The Role to give the Login.</param>
/// <param name="PersonId">The Person the Login belongs to, or <see langword="null"/> to link the one Person whose email matches exactly, if there is one.</param>
public sealed record InviteLoginRequest(string Email, int RoleId, int? PersonId = null);

/// <summary>How an invitation ended.</summary>
public enum InviteLoginOutcome
{
    /// <summary>The Login was created and the invitation sent.</summary>
    Invited = 1,

    /// <summary>The email already has a Login. Nothing was sent.</summary>
    EmailAlreadyHasLogin = 2,

    /// <summary>The text is not an email address.</summary>
    EmailNotValid = 3,

    /// <summary>There is no such Role, or no such Person, in this church.</summary>
    RoleOrPersonNotFound = 4,
}

/// <summary>The answer to an invitation.</summary>
/// <param name="Outcome">How it ended.</param>
/// <param name="LoginId">The new Login, when <see cref="InviteLoginOutcome.Invited"/>.</param>
/// <param name="PersonId">The Person the Login was linked to, if any.</param>
public sealed record InviteLoginResult(InviteLoginOutcome Outcome, int? LoginId = null, int? PersonId = null);

/// <summary>Invites someone to use the application. Needs the permission to change Settings.</summary>
/// <remarks>Implemented in Domain by <c>InviteLoginService</c>.</remarks>
public interface IInviteLoginService
{
    /// <summary>Creates the Login in an invited state and sends the invitation.</summary>
    /// <param name="request">The email, Role and optional Person.</param>
    /// <param name="cancellationToken">Cancels the invitation.</param>
    /// <returns>How it ended.</returns>
    /// <exception cref="NotPermittedException">The current Login may not change Settings.</exception>
    Task<InviteLoginResult> InviteAsync(InviteLoginRequest request, CancellationToken cancellationToken = default);
}
