using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;

namespace ChurchConnections.Domain.Import;

/// <summary>
/// The Membership status a Source system's text for it lands on, kept by foreign key so that renaming the Membership
/// status on the Lists page does not break the Import. Remembered once the Admin has chosen it for a value the Import did not recognise.
/// </summary>
public class ImportMembershipStatusValue : IChurchScoped
{
    /// <summary>The mapping's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Source system.</summary>
    public int SourceSystemId { get; set; }

    /// <summary>The Source system.</summary>
    public SourceSystem? SourceSystem { get; set; }

    /// <summary>The Source system's text, trimmed, as it appears in the export. One mapping per Source system and text, compared without regard to case.</summary>
    public required string SourceValue { get; set; }

    /// <summary>The Membership status it lands on.</summary>
    public int MembershipStatusId { get; set; }

    /// <summary>The Membership status it lands on.</summary>
    public MembershipStatus? MembershipStatus { get; set; }
}
