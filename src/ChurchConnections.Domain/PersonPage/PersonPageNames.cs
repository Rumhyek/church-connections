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
    public required Dictionary<int, PersonNamed> Persons { get; init; }

    /// <summary>Each Household's name and address.</summary>
    public required Dictionary<int, HouseholdNamed> Households { get; init; }

    /// <summary>Each Team's name.</summary>
    public required Dictionary<int, string> Teams { get; init; }

    /// <summary>Each Rule's short name.</summary>
    public required Dictionary<int, string> Rules { get; init; }

    /// <summary>Each Membership status's name.</summary>
    public required Dictionary<int, string> Statuses { get; init; }

    /// <summary>Each Kind's name, picture and color.</summary>
    public required Dictionary<int, KindNamed> Kinds { get; init; }

    /// <summary>Each Reason's name and whether it is Sensitive.</summary>
    public required Dictionary<int, ReasonNamed> Reasons { get; init; }

    /// <summary>Each Circumstance type's name, whether it is Sensitive, whether it is temporary and its default review period.</summary>
    public required Dictionary<int, CircumstanceTypeNamed> CircumstanceTypes { get; init; }

    /// <summary>Each Need's text. The text is only shown after it has passed through the Reason field's privacy.</summary>
    public required Dictionary<int, string> NeedTexts { get; init; }
}

/// <summary>A Person's names for <see cref="PersonPageNames.Persons"/>.</summary>
/// <param name="FirstName">The first name.</param>
/// <param name="FullName">The first and last name.</param>
internal sealed record PersonNamed(string FirstName, string FullName);

/// <summary>A Household's name and address for <see cref="PersonPageNames.Households"/>.</summary>
/// <param name="Name">The Household's name.</param>
/// <param name="Address">The address, or <see langword="null"/>.</param>
internal sealed record HouseholdNamed(string Name, string? Address)
{
    /// <summary>What a Household that is not in the list reads as.</summary>
    public static HouseholdNamed Unknown { get; } = new(string.Empty, null);
}

/// <summary>A Kind's name and mark for <see cref="PersonPageNames.Kinds"/>.</summary>
/// <param name="Name">The Kind's name.</param>
/// <param name="Picture">The picture of its mark.</param>
/// <param name="Color">The color of its mark.</param>
internal sealed record KindNamed(string Name, KindPicture Picture, KindColor Color);

/// <summary>A Reason's name for <see cref="PersonPageNames.Reasons"/>.</summary>
/// <param name="Name">The Reason's name.</param>
/// <param name="IsSensitive">Whether the Reason is Sensitive.</param>
internal sealed record ReasonNamed(string Name, bool IsSensitive);

/// <summary>A Circumstance type's name and review period for <see cref="PersonPageNames.CircumstanceTypes"/>.</summary>
/// <param name="Name">The type's name.</param>
/// <param name="IsSensitive">Whether the type is Sensitive.</param>
/// <param name="IsTemporary">Whether a Circumstance of this type ends or is reviewed.</param>
/// <param name="DefaultReviewDays">The default review period, or <see langword="null"/>.</param>
internal sealed record CircumstanceTypeNamed(string Name, bool IsSensitive, bool IsTemporary, int? DefaultReviewDays);
