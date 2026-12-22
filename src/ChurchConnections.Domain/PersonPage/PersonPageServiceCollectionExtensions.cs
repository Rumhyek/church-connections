using ChurchConnections.Abstractions.Person;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Domain.PersonPage;

/// <summary>Registers the Services of the Person page with the host's service collection.</summary>
public static class PersonPageServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Person page's Services. The host must also have registered a <see cref="TimeProvider"/>, called
    /// <c>AddChurchConnectionsDomain</c> and <c>AddChurchConnectionsAccess</c>.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddChurchConnectionsPersonPage(this IServiceCollection services)
    {
        services.AddScoped<IGetPersonService, GetPersonService>();
        services.AddScoped<IGetPersonTimelineService, GetPersonTimelineService>();
        services.AddScoped<IAddCircumstanceService, AddCircumstanceService>();
        services.AddScoped<IEndCircumstanceService, EndCircumstanceService>();
        services.AddScoped<IExtendCircumstanceService, ExtendCircumstanceService>();
        services.AddScoped<IRaiseNeedService, RaiseNeedService>();
        services.AddScoped<ICloseNeedService, CloseNeedService>();
        services.AddScoped<ISetPreferenceService, SetPreferenceService>();
        services.AddScoped<ISetMembershipStatusService, SetMembershipStatusService>();
        return services;
    }
}
