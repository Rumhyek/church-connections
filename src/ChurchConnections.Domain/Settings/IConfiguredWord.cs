using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// A word on one of the four lists a church configures (Kinds, Reasons, Membership statuses, Circumstance types): a row with
/// an identifier that everything using the word refers to, a name that can be changed, and a place in the list. Removing a
/// word sets <see cref="ISoftDeletable.IsDeleted"/>. The Lists section saves all four through <see cref="WordListSaver"/>.
/// </summary>
public interface IConfiguredWord : ISoftDeletable
{
    /// <summary>The word's identifier.</summary>
    int Id { get; }

    /// <summary>The word's name. Renaming changes this one value and so shows everywhere at once.</summary>
    string Name { get; set; }

    /// <summary>The place of the word in pickers, lowest first.</summary>
    int SortOrder { get; set; }
}
