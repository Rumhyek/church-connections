namespace ChurchConnections.Abstractions.Settings;

/// <summary>One Kind as the Lists section reads it.</summary>
/// <param name="Id">The Kind's identifier.</param>
/// <param name="Name">The Kind's name.</param>
/// <param name="Picture">The picture of its mark on a Timeline.</param>
/// <param name="Color">The color of its mark on a Timeline.</param>
/// <param name="RuleCount">How many Rules, not retired, accept it.</param>
/// <param name="ConnectionCount">How many Connections are of this Kind.</param>
/// <param name="CanRemove">Whether nothing uses the Kind, so it may be removed.</param>
public sealed record KindWord(int Id, string Name, KindPicture Picture, KindColor Color, int RuleCount, int ConnectionCount, bool CanRemove);

/// <summary>One Reason as the Lists section reads it.</summary>
/// <param name="Id">The Reason's identifier.</param>
/// <param name="Name">The Reason's name.</param>
/// <param name="IsSensitive">Whether a Role without access sees a neutral label in place of it.</param>
/// <param name="RuleCount">How many Rules, not retired, accept it.</param>
/// <param name="ConnectionCount">How many Connections carry it.</param>
/// <param name="NeedCount">How many Needs carry it.</param>
/// <param name="CanRemove">Whether nothing uses the Reason, so it may be removed.</param>
public sealed record ReasonWord(int Id, string Name, bool IsSensitive, int RuleCount, int ConnectionCount, int NeedCount, bool CanRemove);

/// <summary>One Membership status as the Lists section reads it.</summary>
/// <param name="Id">The status's identifier.</param>
/// <param name="Name">The status's name.</param>
/// <param name="CountsAsActive">Whether a Person with it counts toward Uncovered.</param>
/// <param name="RuleCount">How many Rules, not retired, cover it.</param>
/// <param name="PersonCount">How many Persons have it.</param>
/// <param name="CanRemove">Whether nothing uses the status, so it may be removed.</param>
public sealed record MembershipStatusWord(int Id, string Name, bool CountsAsActive, int RuleCount, int PersonCount, bool CanRemove);

/// <summary>One Circumstance type as the Lists section reads it.</summary>
/// <param name="Id">The type's identifier.</param>
/// <param name="Name">The type's name.</param>
/// <param name="IsTemporary">Whether a Circumstance of this type is temporary and asks for a review. Otherwise it is ongoing.</param>
/// <param name="DefaultReviewDays">The days to the review date of a new temporary Circumstance, 1 to 365. <see langword="null"/> for an ongoing type.</param>
/// <param name="IsSensitive">Whether a Role without access sees a neutral label in place of it.</param>
/// <param name="RuleCount">How many Rules, not retired, cover it.</param>
/// <param name="PersonCount">How many Persons have it now.</param>
/// <param name="CanRemove">Whether nothing uses the type, so it may be removed.</param>
public sealed record CircumstanceTypeWord(
    int Id, string Name, bool IsTemporary, int? DefaultReviewDays, bool IsSensitive, int RuleCount, int PersonCount, bool CanRemove);

/// <summary>The four lists the Lists section shows, each in the order the church keeps it.</summary>
/// <param name="Kinds">The Kinds.</param>
/// <param name="Reasons">The Reasons.</param>
/// <param name="MembershipStatuses">The Membership statuses.</param>
/// <param name="CircumstanceTypes">The Circumstance types.</param>
public sealed record ListsOverview(
    IReadOnlyList<KindWord> Kinds,
    IReadOnlyList<ReasonWord> Reasons,
    IReadOnlyList<MembershipStatusWord> MembershipStatuses,
    IReadOnlyList<CircumstanceTypeWord> CircumstanceTypes);
