using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>Says which fields the current Login may see. See <see cref="IGetFieldVisibilityService"/>.</summary>
/// <param name="fields">Makes the scope, the same one that redacts what read Services return.</param>
public sealed class GetFieldVisibilityService(IGetFieldAccessProcessor fields) : IGetFieldVisibilityService
{
    /// <inheritdoc />
    public async Task<FieldVisibility> GetAsync(FieldContext context, int? personId = null, CancellationToken cancellationToken = default)
    {
        var scope = await fields.GetAsync(context, cancellationToken);
        var access = personId is { } id ? scope.For(id) : scope.ForRoleAlone();
        return new FieldVisibility(
            context,
            access.NotesEnabled,
            access.CanSee(BuiltInField.Note),
            access.CanSee(BuiltInField.Mood),
            access.CanSee(BuiltInField.Reason),
            access.CanSee(BuiltInField.Circumstance),
            access.SensitiveInFull,
            scope.CustomFieldIds.Where(access.CanSeeCustomField).Order().ToList());
    }
}
