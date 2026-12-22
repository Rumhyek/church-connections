using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using Microsoft.AspNetCore.Identity;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// An account for someone who uses the application: the ASP.NET Core Identity user, with no password (the email is the
/// user name). Given by invitation, and independent of being a Caregiver: it is optionally linked to a Person.
/// </summary>
/// <remarks>
/// The sign-in issue builds the sign-in behaviour. The Identity tables that go with this user (claims, external logins
/// and tokens) hold only what Identity itself keeps for a Login and carry no church ID of their own.
/// </remarks>
public class Login : IdentityUser<int>, IChurchScoped, ISoftDeletable
{
    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Login's one Role.</summary>
    public int RoleId { get; set; }

    /// <summary>The Login's one Role.</summary>
    public Role? Role { get; set; }

    /// <summary>The Person the Login is linked to, if any.</summary>
    public int? PersonId { get; set; }

    /// <summary>The Person the Login is linked to, if any.</summary>
    public Person? Person { get; set; }

    /// <summary>When the Login was invited.</summary>
    public DateTimeOffset? InvitedAt { get; set; }

    /// <summary>The Login that invited this one.</summary>
    public int? InvitedByLoginId { get; set; }

    /// <summary>When the Login last signed in.</summary>
    public DateTimeOffset? LastSignedInAt { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }
}
