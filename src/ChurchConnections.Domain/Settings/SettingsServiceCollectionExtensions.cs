using ChurchConnections.Abstractions.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Domain.Settings;

/// <summary>Registers the Settings pages' Services and Processors with the host's service collection.</summary>
public static class SettingsServiceCollectionExtensions
{
    /// <summary>
    /// Registers what the Settings frame and its sections need. Each Settings ticket adds its own lines here: its
    /// Services, and one <see cref="IGetSettingsSectionSummaryProcessor"/> for its section's line. The host must also have
    /// called <c>AddChurchConnectionsDomain</c> and <c>AddChurchConnectionsAccess</c>, and registered a <see cref="TimeProvider"/>.
    /// </summary>
    /// <param name="services">The host's services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddChurchConnectionsSettings(this IServiceCollection services)
    {
        // The frame.
        services.AddScoped<IGetSettingsSummaryService, GetSettingsSummaryService>();

        // Rules.
        services.AddScoped<ILoadRuleWorldProcessor, LoadRuleWorldProcessor>();
        services.AddScoped<IGetSettingsSectionSummaryProcessor, GetRulesSectionSummaryProcessor>();
        services.AddScoped<IGetRulesService, GetRulesService>();
        services.AddScoped<IGetRuleService, GetRuleService>();
        services.AddScoped<IGetRuleChoicesService, GetRuleChoicesService>();
        services.AddScoped<IPreviewRuleService, PreviewRuleService>();
        services.AddScoped<ISaveRuleService, SaveRuleService>();
        services.AddScoped<IRetireRuleService, RetireRuleService>();
        services.AddScoped<IRestoreRuleService, RestoreRuleService>();

        // Teams.
        services.AddScoped<IGetSettingsSectionSummaryProcessor, GetTeamsSectionSummaryProcessor>();
        services.AddScoped<IGetTeamsService, GetTeamsService>();
        services.AddScoped<IGetTeamCaregiverCandidatesService, GetTeamCaregiverCandidatesService>();
        services.AddScoped<IPreviewTeamTypeChangeService, PreviewTeamTypeChangeService>();
        services.AddScoped<ISaveTeamService, SaveTeamService>();

        // Lists.
        services.AddScoped<IGetSettingsSectionSummaryProcessor, GetListsSectionSummaryProcessor>();
        services.AddScoped<IGetListsService, GetListsService>();
        services.AddScoped<IPreviewListRenameService, PreviewListRenameService>();
        services.AddScoped<IGetKindMarkChoicesService, GetKindMarkChoicesService>();
        services.AddScoped<ISaveKindsService, SaveKindsService>();
        services.AddScoped<ISaveReasonsService, SaveReasonsService>();
        services.AddScoped<ISaveMembershipStatusesService, SaveMembershipStatusesService>();
        services.AddScoped<ISaveCircumstanceTypesService, SaveCircumstanceTypesService>();

        // Mood and Timeline length.
        services.AddScoped<IGetSettingsSectionSummaryProcessor, GetMoodSectionSummaryProcessor>();
        services.AddScoped<IGetSettingsSectionSummaryProcessor, GetTimelineSectionSummaryProcessor>();
        services.AddScoped<IGetMoodSettingsService, GetMoodSettingsService>();
        services.AddScoped<ISaveMoodSettingsService, SaveMoodSettingsService>();
        services.AddScoped<IGetTimelineLengthService, GetTimelineLengthService>();
        services.AddScoped<ISaveTimelineLengthService, SaveTimelineLengthService>();

        // Privacy.
        services.AddScoped<IGetSettingsSectionSummaryProcessor, GetPrivacySectionSummaryProcessor>();
        services.AddScoped<IGetPrivacySettingsService, GetPrivacySettingsService>();
        services.AddScoped<ISavePrivacySettingsService, SavePrivacySettingsService>();

        // Logins and Roles. The Login Services are registered by AddChurchConnectionsAccess.
        services.AddScoped<IGetSettingsSectionSummaryProcessor, GetLoginsAndRolesSectionSummaryProcessor>();
        services.AddScoped<IGetLoginsAndRolesService, GetLoginsAndRolesService>();
        services.AddScoped<ILinkLoginToPersonService, LinkLoginToPersonService>();
        services.AddScoped<IFindPersonToLinkService, FindPersonToLinkService>();
        services.AddScoped<IAddRoleService, AddRoleService>();
        services.AddScoped<IRemoveRoleService, RemoveRoleService>();

        // Fine tuning.
        services.AddScoped<IGetFineTuningValuesProcessor, GetFineTuningValuesProcessor>();
        services.AddScoped<IGetSettingsSectionSummaryProcessor, GetFineTuningSectionSummaryProcessor>();
        services.AddScoped<IGetFineTuningService, GetFineTuningService>();
        services.AddScoped<IPreviewFineTuningChangeService, PreviewFineTuningChangeService>();
        services.AddScoped<ISaveFineTuningService, SaveFineTuningService>();
        return services;
    }
}
