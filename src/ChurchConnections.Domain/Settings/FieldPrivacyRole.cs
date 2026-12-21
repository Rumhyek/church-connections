using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Settings;

/// <summary>One <see cref="Role"/> that may see the field of one <see cref="FieldPrivacy"/> row.</summary>
public class FieldPrivacyRole : IChurchScoped
{
    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The field privacy row.</summary>
    public int FieldPrivacyId { get; set; }

    /// <summary>The Role that may see the field.</summary>
    public int RoleId { get; set; }

    /// <summary>The Role that may see the field.</summary>
    public Role? Role { get; set; }
}
