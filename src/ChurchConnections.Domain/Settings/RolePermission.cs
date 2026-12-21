using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Settings;

/// <summary>One permission held by one <see cref="Role"/>. The sign-in issue decides which permissions exist; see <see cref="Permission"/>.</summary>
public class RolePermission : IChurchScoped
{
    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Role.</summary>
    public int RoleId { get; set; }

    /// <summary>The permission held. Mirrored by a lookup table.</summary>
    public Permission Permission { get; set; }
}
