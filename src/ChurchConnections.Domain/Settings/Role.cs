using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// What a Login may see and do, as a set of <see cref="RolePermission"/> rows. Admin and Viewer are built in; a church
/// may add its own. There is no Coordinator Role: who coordinates a Team is a column on the Team (ADR 0010).
/// </summary>
public class Role : IChurchScoped, ISoftDeletable
{
    /// <summary>The Role's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Role's name.</summary>
    public required string Name { get; set; }

    /// <summary>Which built-in Role this is, or <see langword="null"/> for a custom Role. Mirrored by a lookup table; see <see cref="BuiltInRole"/>.</summary>
    public BuiltInRole? BuiltIn { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }

    /// <summary>The permissions the Role holds.</summary>
    public List<RolePermission> Permissions { get; set; } = [];
}
