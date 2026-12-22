namespace ChurchConnections.Abstractions.Settings;

/// <summary>A Kind as the Mood section lists it.</summary>
/// <param name="Id">The Kind's identifier.</param>
/// <param name="Name">The Kind's name.</param>
/// <param name="Picture">The picture of its mark, to draw it beside its name.</param>
/// <param name="Color">The color of its mark.</param>
/// <param name="OffersMood">Whether a Caregiver is asked for Mood faces when logging a Connection of this Kind.</param>
public sealed record MoodKindChoice(int Id, string Name, KindPicture Picture, KindColor Color, bool OffersMood);

/// <summary>What the Mood section shows: the Anchor wording of the five faces, and which Kinds offer Mood.</summary>
/// <param name="Anchors">The five Anchors, from the word for face 1 (the lowest) to the word for face 5.</param>
/// <param name="Kinds">Every Kind, in the church's order.</param>
public sealed record MoodSettings(IReadOnlyList<string> Anchors, IReadOnlyList<MoodKindChoice> Kinds)
{
    /// <summary>The number of faces. It is fixed: an Admin rewords the Anchors and never adds or removes a face.</summary>
    public const int FaceCount = 5;
}

/// <summary>The Mood section as the form saves it.</summary>
/// <param name="Anchors">The five Anchors in face order. Each must have words.</param>
/// <param name="KindIdsOfferingMood">The Kinds that offer Mood. Empty is allowed: no Caregiver is then asked, and the form warns.</param>
public sealed record MoodSettingsDraft(IReadOnlyList<string> Anchors, IReadOnlyList<int> KindIdsOfferingMood);

/// <summary>Gets the Mood section. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>GetMoodSettingsService</c>.</remarks>
public interface IGetMoodSettingsService
{
    /// <summary>Gets the five Anchors and every Kind with whether it offers Mood.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<MoodSettings> GetAsync(CancellationToken cancellationToken = default);
}

/// <summary>Saves the Mood section as one change. Admin only.</summary>
/// <remarks>
/// Implemented in Domain by <c>SaveMoodSettingsService</c>. The reworded Anchors and the Kinds that offer Mood are what the
/// Log form returns from the next read.
/// </remarks>
public interface ISaveMoodSettingsService
{
    /// <summary>Saves the Anchors and which Kinds offer Mood.</summary>
    /// <param name="draft">The section as edited.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>Saved, or the problems: not exactly five Anchors, an Anchor with no words, a Kind that is not there.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<SaveSettingsResult> SaveAsync(MoodSettingsDraft draft, CancellationToken cancellationToken = default);
}
