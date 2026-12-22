using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.PersonPage;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>
/// The base for tests of the Teams, Lists, Mood, Timeline length and Privacy sections. It adds to <see cref="RulesTest"/> a
/// scope that holds the Services of the pages those sections change (Care list, Log, Person), so a test can save a setting
/// and then ask the Service that reads it. Everything is invented.
/// </summary>
public abstract class SettingsSectionsTest : RulesTest
{
    private readonly List<ServiceProvider> sectionProviders = [];

    /// <summary>Makes a scope for a Login with the Settings, Care list, Log and Person Services registered.</summary>
    protected IServiceProvider Call(TestChurch church, int loginId)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IGetCurrentChurchAndLoginProcessor>(new FixedChurchAndLoginProcessor(church.Id, loginId));
        services.AddChurchConnectionsDomain(Database.ConnectionString);
        services.AddSingleton<ISendEmailProcessor>(Email);
        services.AddChurchConnectionsAccess();
        services.AddChurchConnectionsSettings();
        services.AddChurchConnectionsCareList();
        services.AddChurchConnectionsLogConnection();
        services.AddChurchConnectionsPersonPage();
        var provider = services.BuildServiceProvider();
        sectionProviders.Add(provider);
        return provider.CreateScope().ServiceProvider;
    }

    /// <summary>Makes a scope for the church's Admin Login with every page's Services registered.</summary>
    protected IServiceProvider CallAsAdmin(TestChurch church) => Call(church, church.AdminLoginId);

    /// <summary>Opens a built-in field to a Role directly in the database, as an Admin's save in Privacy would.</summary>
    protected static async Task OpenFieldToRoleAsync(TestChurch church, BuiltInField field, string roleName)
    {
        await using var context = church.Context();
        var roleId = await context.Roles.Where(r => r.Name == roleName).Select(r => r.Id).SingleAsync();
        var privacy = await context.FieldPrivacies.Include(p => p.Roles).SingleAsync(p => p.BuiltInField == field);
        privacy.Roles.Add(new FieldPrivacyRole { RoleId = roleId });
        await context.SaveChangesAsync();
    }

    /// <inheritdoc />
    public override async Task DisposeAsync()
    {
        foreach (var provider in sectionProviders)
        {
            await provider.DisposeAsync();
        }

        await base.DisposeAsync();
    }
}
