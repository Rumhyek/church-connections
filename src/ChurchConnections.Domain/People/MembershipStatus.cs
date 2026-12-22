using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.People;

/// <summary>
/// The single standing a Person has with the congregation. A configurable list: a church adds, renames and retires
/// its own.
/// </summary>
public class MembershipStatus : IChurchScoped, Settings.IConfiguredWord
{
    /// <summary>The status's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The status's name, for example member or moved away.</summary>
    public required string Name { get; set; }

    /// <summary>
    /// Whether a Person with this status counts as active, so a Person with no Rule covering them is reported as
    /// Uncovered. Not named <c>IsActive</c>, which the coding standards keep for soft delete.
    /// </summary>
    public bool CountsAsActive { get; set; }

    /// <summary>
    /// Whether a new Rule in the editor starts with this status ticked. Set on the seeded Member and Regular attender and
    /// kept through a rename, so the church's own words never break it.
    /// </summary>
    public bool IsInNewRule { get; set; }

    /// <summary>The place of the status in pickers, lowest first.</summary>
    public int SortOrder { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }
}
