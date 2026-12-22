using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// What one caller may see of one subject, in one context. This is the pure step of ADR 0006: given what was loaded, the
/// caller's Role, whether the subject is on a Team the caller coordinates, and the context, it returns what may leave
/// Domain. Every read Service passes what it loaded through it, so every page, Timeline and Care sheet gives the same
/// answer.
/// </summary>
/// <remarks>
/// A field the caller may not see comes back <see langword="null"/>: absent, with no placeholder that reveals something
/// was there. A Sensitive Reason or Circumstance the caller has no access to comes back as
/// <see cref="LabelledItem.Replacement"/>, carrying neither the name nor the identifier. Make one with
/// <see cref="Create"/>, or ask a <see cref="FieldAccessScope"/>, which knows which Persons are on the caller's Teams.
/// </remarks>
public sealed class FieldAccess
{
    private readonly FieldPrivacySettings settings;
    private readonly int roleId;
    private readonly bool isAdmin;
    private readonly bool viaTeamCoordinator;

    private FieldAccess(FieldPrivacySettings settings, int roleId, bool isAdmin, bool viaTeamCoordinator, FieldContext context)
    {
        this.settings = settings;
        this.roleId = roleId;
        this.isAdmin = isAdmin;
        this.viaTeamCoordinator = viaTeamCoordinator;
        Context = context;
    }

    /// <summary>Screen or print.</summary>
    public FieldContext Context { get; }

    /// <summary>Whether the church has notes on. While off no note is accepted or returned, whatever the field's own settings.</summary>
    public bool NotesEnabled => settings.NotesEnabled;

    /// <summary>Makes the step for one caller and one subject.</summary>
    /// <param name="settings">The church's field privacy.</param>
    /// <param name="roleId">The caller's Role.</param>
    /// <param name="isAdmin">Whether the Role is the built-in Admin, who sees every field on screen.</param>
    /// <param name="subjectIsOnCoordinatedTeam">
    /// Whether the Person, or for a Connection any of its Visitees, is on a Team the caller coordinates. Then the Team
    /// Coordinator column counts as a second way to see a field.
    /// </param>
    /// <param name="context">Screen or print.</param>
    /// <returns>The step.</returns>
    public static FieldAccess Create(
        FieldPrivacySettings settings, int roleId, bool isAdmin, bool subjectIsOnCoordinatedTeam, FieldContext context) =>
        new(settings, roleId, isAdmin, subjectIsOnCoordinatedTeam, context);

    /// <summary>Whether a built-in field may be shown.</summary>
    /// <param name="field">The field.</param>
    /// <returns><see langword="true"/> if it may.</returns>
    public bool CanSee(BuiltInField field)
    {
        if (field == BuiltInField.Note && !settings.NotesEnabled)
        {
            return false;
        }

        return settings.BuiltIn.TryGetValue(field, out var rule) ? CanSee(rule) : isAdmin && Context == FieldContext.Screen;
    }

    /// <summary>Whether a Custom field may be shown.</summary>
    /// <param name="customFieldDefinitionId">The Custom field's definition.</param>
    /// <returns><see langword="true"/> if it may.</returns>
    public bool CanSeeCustomField(int customFieldDefinitionId) =>
        settings.Custom.TryGetValue(customFieldDefinitionId, out var rule) ? CanSee(rule) : isAdmin && Context == FieldContext.Screen;

    /// <summary>
    /// Whether Sensitive Reasons and Circumstances are shown in full. In print they are shown in full only when their
    /// own print flag is on as well.
    /// </summary>
    public bool SensitiveInFull => CanSee(BuiltInField.SensitiveItems);

    /// <summary>Applies the privacy of the Reason field to a Reason.</summary>
    /// <param name="id">The Reason's identifier.</param>
    /// <param name="name">The Reason's name.</param>
    /// <param name="isSensitive">Whether the Reason is marked Sensitive.</param>
    /// <returns>The Reason, the neutral label that replaces it, or <see langword="null"/> when the Reason field is hidden.</returns>
    public LabelledItem? Reason(int id, string name, bool isSensitive) => Item(BuiltInField.Reason, id, name, isSensitive);

    /// <summary>
    /// Applies the privacy of the Circumstance field to a Circumstance's type. Hiding the field hides every Circumstance;
    /// Sensitive then applies to those that remain.
    /// </summary>
    /// <param name="typeId">The Circumstance type's identifier.</param>
    /// <param name="name">The type's name.</param>
    /// <param name="isSensitive">Whether the type is marked Sensitive.</param>
    /// <returns>The type, the neutral label that replaces it, or <see langword="null"/> when the Circumstance field is hidden.</returns>
    public LabelledItem? Circumstance(int typeId, string name, bool isSensitive) => Item(BuiltInField.Circumstance, typeId, name, isSensitive);

    /// <summary>
    /// Applies the privacy of the Reason field to a Need and its text, the one rule for Need text on every page: the text
    /// is withheld when the Need's Reason is Sensitive and the caller may not see it in full, and a withheld text always
    /// comes with the neutral label, even when the Reason field is hidden, so the page can still say a Need exists.
    /// </summary>
    /// <param name="reasonId">The Need's Reason.</param>
    /// <param name="reasonName">The Reason's name.</param>
    /// <param name="reasonIsSensitive">Whether the Reason is marked Sensitive.</param>
    /// <param name="text">What the Need asks.</param>
    /// <returns>The Reason after privacy and the text, or <see langword="null"/> for the text when it is withheld.</returns>
    public NeedReading Need(int reasonId, string reasonName, bool reasonIsSensitive, string text)
    {
        var reason = Reason(reasonId, reasonName, reasonIsSensitive);
        return reasonIsSensitive && (reason is null || reason.IsReplacement)
            ? new NeedReading(reason ?? LabelledItem.Replacement, null)
            : new NeedReading(reason, text);
    }

    /// <summary>
    /// Whether the caller may name a Circumstance type for this Person, which is what choosing it on a form or
    /// answering "the Person already has that" would disclose: any type that is not Sensitive, and a Sensitive one only
    /// when the Circumstance field and Sensitive items are both visible. Offering or confirming a type the caller may not
    /// see would let them probe for it.
    /// </summary>
    /// <param name="isSensitive">Whether the type is marked Sensitive.</param>
    /// <returns><see langword="true"/> if the caller may name the type for this Person.</returns>
    public bool MayNameCircumstanceType(bool isSensitive) => !isSensitive || (CanSee(BuiltInField.Circumstance) && SensitiveInFull);

    /// <summary>Applies the privacy of the Mood field to a Connection's Mood.</summary>
    /// <param name="arrivalFace">The face at the start.</param>
    /// <param name="departureFace">The face at the end.</param>
    /// <param name="enteredByCaregiver">Whether the Caregiver entered it.</param>
    /// <returns>The Mood, or <see langword="null"/> when Mood is hidden or none was recorded: hidden Mood leaves no sign that it was recorded.</returns>
    public MoodReading? Mood(int? arrivalFace, int? departureFace, bool enteredByCaregiver) =>
        CanSee(BuiltInField.Mood) && (arrivalFace is not null || departureFace is not null)
            ? new MoodReading(arrivalFace, departureFace, enteredByCaregiver)
            : null;

    /// <summary>Applies the privacy of the note field to a note.</summary>
    /// <param name="note">The stored note.</param>
    /// <returns>The note, or <see langword="null"/> when notes are off or the field is hidden. A stored note is kept either way.</returns>
    public string? Note(string? note) => CanSee(BuiltInField.Note) ? note : null;

    /// <summary>Applies the privacy of one Custom field to its value.</summary>
    /// <typeparam name="T">The value's type.</typeparam>
    /// <param name="customFieldDefinitionId">The Custom field's definition.</param>
    /// <param name="value">The stored value.</param>
    /// <returns>The value, or <see langword="default"/> when the field is hidden.</returns>
    public T? CustomField<T>(int customFieldDefinitionId, T? value) => CanSeeCustomField(customFieldDefinitionId) ? value : default;

    private LabelledItem? Item(BuiltInField field, int id, string name, bool isSensitive)
    {
        if (!CanSee(field))
        {
            return null;
        }

        return isSensitive && !SensitiveInFull ? LabelledItem.Replacement : new LabelledItem(id, name, false);
    }

    private bool CanSee(FieldRule rule)
    {
        // On screen an Admin sees every field. Otherwise a Role that is ticked sees it, and so does a Coordinator for
        // Persons on their Teams when the column is ticked: either route is enough.
        var allowed = isAdmin
            || rule.RoleIds.Contains(roleId)
            || (viaTeamCoordinator && rule.TeamCoordinatorSees);

        // Paper is safer than the screen: the print flag must be on for everyone, an Admin included, and the column
        // never puts a field on paper by itself.
        return Context == FieldContext.Print ? allowed && rule.MayPrint : allowed;
    }
}

/// <summary>A Need after field privacy: see <see cref="FieldAccess.Need"/>.</summary>
/// <param name="Reason">The Reason, the neutral label that replaces it, or <see langword="null"/> when the Reason field is hidden and the text is not withheld.</param>
/// <param name="Text">What the Need asks, or <see langword="null"/> when it is withheld.</param>
public sealed record NeedReading(LabelledItem? Reason, string? Text);
