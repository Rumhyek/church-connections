namespace ChurchConnections.Abstractions.Settings;

/// <summary>The four configurable lists the Lists section edits.</summary>
public enum ConfiguredList
{
    /// <summary>How a Connection was made.</summary>
    Kinds = 1,

    /// <summary>Why a Connection was made.</summary>
    Reasons = 2,

    /// <summary>The standing a Person has with the congregation.</summary>
    MembershipStatuses = 3,

    /// <summary>Something true of a Person that affects their care.</summary>
    CircumstanceTypes = 4,
}

/// <summary>What renaming a word touches, shown under the word before Save.</summary>
/// <param name="RuleCount">How many Rules, not retired, name the word.</param>
/// <param name="OtherCount">How many Connections, Persons or Needs name the word: Connections for a Kind or Reason, Persons for a Membership status or Circumstance type.</param>
/// <param name="NameIsTaken">Whether another word on the list already has the new name, ignoring case.</param>
/// <param name="Sentence">What the form says: "This renames it on 83 Connections and 1 Rule.", or that nothing uses it yet, or that the name is taken.</param>
public sealed record ListRenamePreview(int RuleCount, int OtherCount, bool NameIsTaken, string Sentence);

/// <summary>Says what renaming a word would touch, without changing anything. Admin only.</summary>
/// <remarks>
/// Implemented in Domain by <c>PreviewListRenameService</c>. Everything that uses a word refers to its identifier, so a
/// rename shows everywhere at once, history included, and the Save Services for each list make it.
/// </remarks>
public interface IPreviewListRenameService
{
    /// <summary>Previews renaming a word.</summary>
    /// <param name="list">The list the word is on.</param>
    /// <param name="wordId">The word's identifier.</param>
    /// <param name="newName">The name the Admin typed.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The counts, whether the name is taken, and the sentence for the form.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<ListRenamePreview> PreviewAsync(ConfiguredList list, int wordId, string newName, CancellationToken cancellationToken = default);
}
