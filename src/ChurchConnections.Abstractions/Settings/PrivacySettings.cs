namespace ChurchConnections.Abstractions.Settings;

/// <summary>A Role as a column of the Privacy table.</summary>
/// <param name="Id">The Role's identifier.</param>
/// <param name="Name">The Role's name.</param>
/// <param name="IsAdmin">Whether this is the built-in Admin Role, whose column is ticked and cannot be changed.</param>
public sealed record PrivacyRole(int Id, string Name, bool IsAdmin);

/// <summary>
/// One row of the Privacy table: a field, the Roles that see it, whether a Team's Coordinator sees it for the Persons on the
/// Teams they coordinate, and whether it prints. Also what the form sends back for that row.
/// </summary>
/// <param name="BuiltIn">The built-in field, or <see langword="null"/> for a Custom field.</param>
/// <param name="CustomFieldDefinitionId">The Custom field, or <see langword="null"/> for a built-in field. Exactly one of this and <paramref name="BuiltIn"/> is set.</param>
/// <param name="Name">The name shown for the row. Ignored when saving.</param>
/// <param name="RoleIds">The Roles that see the field. The Admin Role is always among them, whatever is saved.</param>
/// <param name="TeamCoordinatorSees">Whether a Team's Coordinator sees the field for Persons on the Teams they coordinate, whatever their Role. For the Sensitive items row it says whether a Coordinator sees them in full. Not a Role.</param>
/// <param name="MayPrint">Whether the field may appear on a printed Care sheet.</param>
public sealed record PrivacyField(
    BuiltInField? BuiltIn, int? CustomFieldDefinitionId, string Name, IReadOnlyList<int> RoleIds, bool TeamCoordinatorSees, bool MayPrint);

/// <summary>What the Privacy section shows.</summary>
/// <param name="NotesEnabled">Whether a note can be added to a Connection. Off until an Admin turns it on.</param>
/// <param name="Roles">The columns, in order: Admin, Viewer, then each custom Role. A Team's Coordinator is not among them.</param>
/// <param name="Fields">The rows: note, Mood, Reason, Circumstance, Sensitive items, then each Custom field.</param>
public sealed record PrivacySettings(bool NotesEnabled, IReadOnlyList<PrivacyRole> Roles, IReadOnlyList<PrivacyField> Fields);

/// <summary>The Privacy section as the form saves it, all together.</summary>
/// <param name="NotesEnabled">Whether a note can be added to a Connection.</param>
/// <param name="Fields">The rows to save. A row left out is left as it is. The ticks of the Note row are saved as sent even while notes are off.</param>
public sealed record PrivacySettingsDraft(bool NotesEnabled, IReadOnlyList<PrivacyField> Fields);

/// <summary>Gets the Privacy section. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>GetPrivacySettingsService</c>.</remarks>
public interface IGetPrivacySettingsService
{
    /// <summary>Gets the notes switch, the Role columns and a row for every field.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The settings. A Custom field with no settings yet is a row with nothing ticked.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<PrivacySettings> GetAsync(CancellationToken cancellationToken = default);
}

/// <summary>Saves the Privacy section, the whole table and the notes switch together. Admin only.</summary>
/// <remarks>
/// Implemented in Domain by <c>SavePrivacySettingsService</c>. This only records the settings. They are enforced where data is
/// read, by <c>IGetFieldAccessProcessor</c> and <see cref="IGetFieldVisibilityService"/>.
/// </remarks>
public interface ISavePrivacySettingsService
{
    /// <summary>Saves the settings.</summary>
    /// <param name="draft">The table as edited.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>Saved, or the problems: a Role or a Custom field that is not there, or a row that names no field or two.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<SaveSettingsResult> SaveAsync(PrivacySettingsDraft draft, CancellationToken cancellationToken = default);
}
