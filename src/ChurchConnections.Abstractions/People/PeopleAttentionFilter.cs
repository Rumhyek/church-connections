namespace ChurchConnections.Abstractions.People;

/// <summary>
/// One of the three attention filters of the People page: the questions that send a leader there from Home. Used in
/// <see cref="PeopleListQuery"/>; the page's address spells them <c>uncovered</c>, <c>review</c> and <c>import</c>.
/// </summary>
public enum PeopleAttentionFilter
{
    /// <summary>The Person is Uncovered: no Rule covers them, directly or through their Household.</summary>
    Uncovered = 1,

    /// <summary>The Person has a temporary Circumstance whose review date is within the Fine tuning lead time or has passed.</summary>
    UpForReview = 2,

    /// <summary>The last Import flagged the Person. For Admins only: anyone else who asks is refused.</summary>
    FlaggedByImport = 3,
}
