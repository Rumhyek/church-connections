namespace ChurchConnections.Abstractions.Settings;

/// <summary>The outcome of saving one of the four lists.</summary>
/// <param name="Problems">Plain sentences the form shows, one for each reason the list was not saved. Empty when it was. Nothing is saved while there is a problem.</param>
public sealed record SaveListResult(IReadOnlyList<string> Problems)
{
    /// <summary>Whether the list was saved.</summary>
    public bool IsSaved => Problems.Count == 0;
}

/// <summary>A Kind as the list form edits it.</summary>
/// <param name="Id">The Kind's identifier, or <see langword="null"/> for a Kind being added.</param>
/// <param name="Name">The name.</param>
/// <param name="Picture">The picture of its mark. Required for a Kind being added, and from the fixed set. Ignored for a Kind that is already there: a mark is chosen on adding only.</param>
/// <param name="Color">The color of its mark. Required for a Kind being added, and from the fixed set. Ignored for a Kind that is already there.</param>
public sealed record KindDraft(int? Id, string Name, KindPicture? Picture, KindColor? Color);

/// <summary>A Reason as the list form edits it.</summary>
/// <param name="Id">The Reason's identifier, or <see langword="null"/> for a Reason being added.</param>
/// <param name="Name">The name.</param>
/// <param name="IsSensitive">Whether a Role without access sees a neutral label in place of it.</param>
public sealed record ReasonDraft(int? Id, string Name, bool IsSensitive);

/// <summary>A Membership status as the list form edits it.</summary>
/// <param name="Id">The status's identifier, or <see langword="null"/> for a status being added.</param>
/// <param name="Name">The name.</param>
/// <param name="CountsAsActive">Whether a Person with it counts toward Uncovered.</param>
public sealed record MembershipStatusDraft(int? Id, string Name, bool CountsAsActive);

/// <summary>A Circumstance type as the list form edits it.</summary>
/// <param name="Id">The type's identifier, or <see langword="null"/> for a type being added.</param>
/// <param name="Name">The name.</param>
/// <param name="IsTemporary">Whether it is temporary. A new type starts temporary with a review period of 30 days.</param>
/// <param name="DefaultReviewDays">The days to the review date, 1 to 365, required when temporary. Ignored when ongoing: an ongoing type has none.</param>
/// <param name="IsSensitive">Whether a Role without access sees a neutral label in place of it.</param>
public sealed record CircumstanceTypeDraft(int? Id, string Name, bool IsTemporary, int? DefaultReviewDays, bool IsSensitive);

/// <summary>Saves the whole Kinds list as one change. Admin only.</summary>
/// <remarks>
/// Implemented in Domain by <c>SaveKindsService</c>. The list is the words kept (with their names, and a new name is a
/// rename), the words added (no identifier) and, by their absence, the words removed. A word removed while something uses
/// it is refused, whatever the page sent. The words take the order of the list.
/// </remarks>
public interface ISaveKindsService
{
    /// <summary>Saves the list.</summary>
    /// <param name="kinds">The Kinds as edited, in order.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>Saved, or the problems: an empty or repeated name, a new Kind with no picture or color or one outside the set, a word removed that is in use.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<SaveListResult> SaveAsync(IReadOnlyList<KindDraft> kinds, CancellationToken cancellationToken = default);
}

/// <summary>Saves the whole Reasons list as one change. Admin only. Works as <see cref="ISaveKindsService"/> does.</summary>
/// <remarks>Implemented in Domain by <c>SaveReasonsService</c>.</remarks>
public interface ISaveReasonsService
{
    /// <summary>Saves the list.</summary>
    /// <param name="reasons">The Reasons as edited, in order.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>Saved, or the problems.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<SaveListResult> SaveAsync(IReadOnlyList<ReasonDraft> reasons, CancellationToken cancellationToken = default);
}

/// <summary>Saves the whole Membership statuses list as one change. Admin only. Works as <see cref="ISaveKindsService"/> does.</summary>
/// <remarks>Implemented in Domain by <c>SaveMembershipStatusesService</c>.</remarks>
public interface ISaveMembershipStatusesService
{
    /// <summary>Saves the list.</summary>
    /// <param name="statuses">The Membership statuses as edited, in order.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>Saved, or the problems.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<SaveListResult> SaveAsync(IReadOnlyList<MembershipStatusDraft> statuses, CancellationToken cancellationToken = default);
}

/// <summary>Saves the whole Circumstance types list as one change. Admin only. Works as <see cref="ISaveKindsService"/> does.</summary>
/// <remarks>Implemented in Domain by <c>SaveCircumstanceTypesService</c>.</remarks>
public interface ISaveCircumstanceTypesService
{
    /// <summary>Saves the list.</summary>
    /// <param name="types">The Circumstance types as edited, in order.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>Saved, or the problems, among them a temporary type whose review period is outside 1 to 365 days.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<SaveListResult> SaveAsync(IReadOnlyList<CircumstanceTypeDraft> types, CancellationToken cancellationToken = default);
}
