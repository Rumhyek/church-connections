using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Shell;
using Microsoft.AspNetCore.Authorization;

namespace ChurchConnections.Web.Access;

/// <summary>
/// The authorization policies a page names to require a permission, for example
/// <c>@attribute [Authorize(Policy = Policies.SeeInsights)]</c>. The policy asks <see cref="IGetCurrentUserService"/>, so
/// it follows the Role as it is now. Every page already requires a signed-in Login; a policy adds a permission to that.
/// A page that offers Team actions checks <see cref="CurrentUser.CanActForTeam"/> instead, and the Service refuses
/// regardless.
/// </summary>
public static class Policies
{
    /// <summary>Requires See Care lists.</summary>
    public const string SeeCareLists = nameof(Permission.SeeCareLists);

    /// <summary>Requires See Timelines.</summary>
    public const string SeeTimelines = nameof(Permission.SeeTimelines);

    /// <summary>Requires See Insights.</summary>
    public const string SeeInsights = nameof(Permission.SeeInsights);

    /// <summary>Requires Change Settings, which only the Admin Role holds.</summary>
    public const string ChangeSettings = nameof(Permission.ChangeSettings);

    /// <summary>Registers one policy for each permission.</summary>
    /// <param name="options">The authorization options.</param>
    public static void Add(AuthorizationOptions options)
    {
        foreach (var permission in Enum.GetValues<Permission>())
        {
            options.AddPolicy(permission.ToString(), policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(permission)));
        }
    }
}

/// <summary>A requirement that the Login's Role holds a permission.</summary>
/// <param name="Permission">The permission.</param>
public sealed record PermissionRequirement(Permission Permission) : IAuthorizationRequirement;

/// <summary>Meets a <see cref="PermissionRequirement"/> from <see cref="IGetCurrentUserService"/>.</summary>
/// <param name="users">Says what the current Login holds.</param>
public sealed class PermissionHandler(IGetCurrentUserService users) : AuthorizationHandler<PermissionRequirement>
{
    /// <inheritdoc />
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        try
        {
            if ((await users.GetAsync()).Has(requirement.Permission))
            {
                context.Succeed(requirement);
            }
        }
        catch (NotPermittedException)
        {
            // No Login, or one that was removed: the requirement is not met.
        }
    }
}
