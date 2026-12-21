using ChurchConnections.Abstractions.People;
using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.People;

/// <summary>
/// A Person's stated wish about who visits them. At most one per Person; no row means no Preference.
/// </summary>
public class Preference : IChurchScoped
{
    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Person the Preference belongs to. Also this row's key: a Person has at most one.</summary>
    public int PersonId { get; set; }

    /// <summary>The Person the Preference belongs to.</summary>
    public Person? Person { get; set; }

    /// <summary>What the Person wishes. Mirrored by a lookup table; see <see cref="PreferenceKind"/>.</summary>
    public PreferenceKind Kind { get; set; }

    /// <summary>The named Caregiver. Set exactly when <see cref="Kind"/> is <see cref="PreferenceKind.NamedCaregiver"/>.</summary>
    public int? NamedCaregiverId { get; set; }

    /// <summary>The named Caregiver.</summary>
    public Person? NamedCaregiver { get; set; }
}
