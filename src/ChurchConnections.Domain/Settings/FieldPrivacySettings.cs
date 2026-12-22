using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>The three privacy settings of one field, as the pure step reads them. Loaded from a <see cref="FieldPrivacy"/> row and its Roles.</summary>
/// <param name="RoleIds">The Roles that may see the field.</param>
/// <param name="TeamCoordinatorSees">Whether a Team's Coordinator sees it for Persons on the Teams they coordinate, whatever their Role.</param>
/// <param name="MayPrint">Whether it may appear in print.</param>
public sealed record FieldRule(IReadOnlySet<int> RoleIds, bool TeamCoordinatorSees, bool MayPrint);

/// <summary>
/// The church's field privacy as plain data, so <see cref="FieldAccess"/> can be a pure step with no database in it.
/// A field with no row is treated as seen by nobody and not printable, which is the cautious reading.
/// </summary>
/// <param name="NotesEnabled">Whether the church has notes on.</param>
/// <param name="BuiltIn">The rule of each built-in field.</param>
/// <param name="Custom">The rule of each Custom field, by definition identifier.</param>
public sealed record FieldPrivacySettings(
    bool NotesEnabled,
    IReadOnlyDictionary<BuiltInField, FieldRule> BuiltIn,
    IReadOnlyDictionary<int, FieldRule> Custom);
