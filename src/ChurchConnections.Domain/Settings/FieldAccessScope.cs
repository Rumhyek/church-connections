using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// The current Login's field privacy for one read, in one context: it knows the settings, the Role and the Persons on the
/// Teams the Login coordinates, and hands out a <see cref="FieldAccess"/> for each subject. Made by
/// <see cref="IGetFieldAccessProcessor"/>.
/// </summary>
/// <param name="settings">The church's field privacy.</param>
/// <param name="roleId">The caller's Role.</param>
/// <param name="isAdmin">Whether the Role is the built-in Admin.</param>
/// <param name="personIdsOnCoordinatedTeams">The Persons on the Teams the caller coordinates. Empty for a caller who coordinates nothing.</param>
/// <param name="context">Screen or print.</param>
public sealed class FieldAccessScope(
    FieldPrivacySettings settings,
    int roleId,
    bool isAdmin,
    IReadOnlySet<int> personIdsOnCoordinatedTeams,
    FieldContext context)
{
    /// <summary>Screen or print.</summary>
    public FieldContext Context => context;

    /// <summary>The identifiers of the church's Custom field definitions.</summary>
    public IEnumerable<int> CustomFieldIds => settings.Custom.Keys;

    /// <summary>
    /// Gets the step for a subject: a Person, or for a Connection all of its Visitees. A field of a Connection is seen
    /// through the Team Coordinator column when any Visitee is on a Team the caller coordinates.
    /// </summary>
    /// <param name="personIds">The Person, or the Connection's Visitees. Empty for something that belongs to no Person.</param>
    /// <returns>The step.</returns>
    public FieldAccess For(IEnumerable<int> personIds) =>
        FieldAccess.Create(settings, roleId, isAdmin, personIds.Any(personIdsOnCoordinatedTeams.Contains), context);

    /// <summary>Gets the step for one Person.</summary>
    /// <param name="personId">The Person.</param>
    /// <returns>The step.</returns>
    public FieldAccess For(int personId) => For([personId]);

    /// <summary>Gets the step for something that belongs to no Person, which follows the Role alone.</summary>
    /// <returns>The step.</returns>
    public FieldAccess ForRoleAlone() => For([]);
}
