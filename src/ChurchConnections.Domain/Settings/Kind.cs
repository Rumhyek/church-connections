using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Settings;

/// <summary>How a Connection was made: visit, call, card and so on. A configurable list.</summary>
public class Kind : IChurchScoped, IConfiguredWord
{
    /// <summary>The Kind's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Kind's name.</summary>
    public required string Name { get; set; }

    /// <summary>The picture of the Kind's mark on a Timeline. Mirrored by a lookup table; see <see cref="KindPicture"/>.</summary>
    public KindPicture Picture { get; set; }

    /// <summary>The color of the Kind's mark on a Timeline. Mirrored by a lookup table; see <see cref="KindColor"/>.</summary>
    public KindColor Color { get; set; }

    /// <summary>Whether Mood is offered for a Connection of this Kind: faces for a visit or a call and not for a card.</summary>
    public bool OffersMood { get; set; }

    /// <summary>The place of the Kind in pickers, lowest first.</summary>
    public int SortOrder { get; set; }

    /// <inheritdoc />
    public bool IsDeleted { get; set; }
}
