using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Shell;
using ChurchConnections.Domain.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Domain.Data;

/// <summary>Registers sign-in, Roles, authorization and field privacy with the host's service collection.</summary>
public static class AccessServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Services and Processors of sign-in, invitation, Roles, authorization and field privacy. The host
    /// must also register <see cref="IGetCurrentChurchAndLoginProcessor"/>, an <see cref="ISendEmailProcessor"/> (see
    /// <see cref="AddDevelopmentEmail"/>), a <see cref="TimeProvider"/> and <see cref="AccessOptions"/>, and must have
    /// called <see cref="DomainServiceCollectionExtensions.AddChurchConnectionsDomain"/>.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddChurchConnectionsAccess(this IServiceCollection services)
    {
        services.AddOptions<AccessOptions>();
        services.AddSingleton<UnknownEmailAttempts>();

        services.AddScoped<IGetCurrentAccessProcessor, GetCurrentAccessProcessor>();
        services.AddScoped<IAuthorizeActionProcessor, AuthorizeActionProcessor>();
        services.AddScoped<IGetPersonIdsOnTeamsProcessor, GetPersonIdsOnTeamsProcessor>();
        services.AddScoped<IGetFieldAccessProcessor, GetFieldAccessProcessor>();
        services.AddScoped<ICreateFirstAdminProcessor, CreateFirstAdminProcessor>();
        services.AddScoped<IValidateLoginSessionProcessor, ValidateLoginSessionProcessor>();

        services.AddScoped<IGetCurrentUserService, GetCurrentUserService>();
        services.AddScoped<IGetFieldVisibilityService, GetFieldVisibilityService>();
        services.AddScoped<IRequestSignInCodeService, RequestSignInCodeService>();
        services.AddScoped<IVerifySignInCodeService, VerifySignInCodeService>();
        services.AddScoped<IInviteLoginService, InviteLoginService>();
        services.AddScoped<IRemoveLoginService, RemoveLoginService>();
        services.AddScoped<IChangeLoginRoleService, ChangeLoginRoleService>();
        return services;
    }

    /// <summary>
    /// Registers <see cref="DevelopmentSendEmailProcessor"/>, which writes codes to the log and sends nothing. Resolving
    /// it in production fails, so a deployment cannot run on it by mistake.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddDevelopmentEmail(this IServiceCollection services)
    {
        services.AddScoped<ISendEmailProcessor, DevelopmentSendEmailProcessor>();
        return services;
    }
}
