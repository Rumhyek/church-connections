using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.PersonPage;

/// <summary>
/// The names of everything a Person page names, read once for the call: Persons, Households, Teams, Rules, Kinds,
/// Reasons and Circumstance types, retired ones included so history reads as it was written. Used inside
/// <see cref="GetPersonService"/> and <see cref="GetPersonTimelineService"/>.
/// </summary>
internal sealed class PersonPageNames
{
    /// <summary>Each Person's first name and whole name.</summary>
    public required Dictionary<int, (string FirstName, string FullName)> Persons { get; init; }

    /// <summary>Each Household's name and address.</summary>
    public required Dictionary<int, (string Name, string? Address)> Households { get; init; }

    /// <summary>Each Team's name.</summary>
    public required Dictionary<int, string> Teams { get; init; }

    /// <summary>Each Rule's short name.</summary>
    public required Dictionary<int, string> Rules { get; init; }

    /// <summary>Each Membership status's name.</summary>
    public required Dictionary<int, string> Statuses { get; init; }

    /// <summary>Each Kind's name, picture and color.</summary>
    public required Dictionary<int, (string Name, KindPicture Picture, KindColor Color)> Kinds { get; init; }

    /// <summary>Each Reason's name and whether it is Sensitive.</summary>
    public required Dictionary<int, (string Name, bool IsSensitive)> Reasons { get; init; }

    /// <summary>Each Circumstance type's name, whether it is Sensitive, whether it is temporary and its default review period.</summary>
    public required Dictionary<int, (string Name, bool IsSensitive, bool IsTemporary, int? DefaultReviewDays)> CircumstanceTypes { get; init; }

    /// <summary>Each Need's text. The text is only shown after it has passed through the Reason field's privacy.</summary>
    public required Dictionary<int, string> NeedTexts { get; init; }
}
