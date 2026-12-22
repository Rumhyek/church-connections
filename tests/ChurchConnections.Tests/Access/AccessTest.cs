using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ChurchConnections.Tests.Access;

/// <summary>
/// The base for tests of sign-in, Roles, authorization and field privacy. It builds the real Services from the same
/// registration the host uses, over the test's database, with the current church and Login set by the test and every
/// email recorded, so a test asks a Service and looks at what came back, what was refused and what was sent.
/// </summary>
public abstract class AccessTest : DatabaseTest
{
    /// <summary>Makes a scope whose current church and Login are the ones given. Pass none for a request nobody has signed in to.</summary>
    protected IServiceProvider As(int? churchId, int? loginId)
        => ServicesFor(churchId, loginId);

    /// <summary>Makes a scope for a church's Admin Login.</summary>
    protected IServiceProvider AsAdmin(TestChurch church) => As(church.Id, church.AdminLoginId);

    /// <summary>Makes a scope for nobody: the anonymous request of the sign-in pages.</summary>
    protected IServiceProvider AsNobody() => As(null, null);

    /// <summary>Adds a Login to a church and returns its identifier.</summary>
    protected async Task<int> AddLoginAsync(TestChurch church, string email, string roleName = "Viewer", int? personId = null, int? roleId = null)
    {
        await using var context = church.Context();
        roleId ??= await context.Roles.Where(r => r.Name == roleName).Select(r => r.Id).SingleAsync();
        var login = new Login
        {
            UserName = email, NormalizedUserName = email.ToUpperInvariant(), Email = email, NormalizedEmail = email.ToUpperInvariant(),
            RoleId = roleId.Value, PersonId = personId, SecurityStamp = Guid.NewGuid().ToString(), LockoutEnabled = true,
            // A Login made here has used its invitation; a test of an unused one invites it through the Service.
            LastSignedInAt = Clock.GetUtcNow(),
        };
        context.Logins.Add(login);
        await context.SaveChangesAsync();
        return login.Id;
    }

    /// <summary>Adds a custom Role holding the permissions given.</summary>
    protected async Task<int> AddCustomRoleAsync(TestChurch church, string name, params Permission[] permissions)
    {
        await using var context = church.Context();
        var role = new Role { Name = name, Permissions = permissions.Select(p => new RolePermission { Permission = p }).ToList() };
        context.Roles.Add(role);
        await context.SaveChangesAsync();
        return role.Id;
    }

    /// <summary>Finds the identifier of a Role by name.</summary>
    protected async Task<int> RoleIdAsync(TestChurch church, string name)
    {
        await using var context = church.Context();
        return await context.Roles.Where(r => r.Name == name).Select(r => r.Id).SingleAsync();
    }
}

/// <summary>An <see cref="ISendEmailProcessor"/> that keeps what it was asked to send.</summary>
public sealed class RecordingEmail : ISendEmailProcessor
{
    /// <summary>The messages, in the order sent.</summary>
    public List<EmailMessage> Sent { get; } = [];

    /// <inheritdoc />
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        Sent.Add(message);
        return Task.CompletedTask;
    }
}
