using ChurchConnections.Abstractions.People;
using ChurchConnections.Domain.LogConnection;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.People;

/// <summary>
/// The one way the application searches Persons by name, so the People page and the Visitee search of the Log form can
/// never disagree: the text is split into words, and every word must be found, in any letter case, anywhere in the first
/// name or the last name. "dorothy quarry" tells two Dorothys apart, and "quarry dorothy" finds the same Person.
/// </summary>
/// <remarks>Used by <see cref="GetPeopleListService"/> (through <see cref="LoadPeopleDirectoryProcessor"/>) and by <see cref="FindVisiteeService"/>.</remarks>
public static class PersonNameSearch
{
    /// <summary>Splits what was typed into the words to look for.</summary>
    /// <param name="text">What was typed. May be <see langword="null"/>.</param>
    /// <returns>The words. Empty when nothing searchable was typed.</returns>
    /// <remarks>The splitting is <see cref="PersonNameWords.Split"/>, shared with the pages that search a list they already hold.</remarks>
    public static IReadOnlyList<string> Words(string? text) => PersonNameWords.Split(text);

    /// <summary>Narrows Persons to those whose name contains every word of the text. With no words, the Persons are returned as they are.</summary>
    /// <param name="persons">The Persons to search.</param>
    /// <param name="text">What was typed.</param>
    /// <returns>The narrowed query.</returns>
    public static IQueryable<Person> WhereNameContainsEveryWord(this IQueryable<Person> persons, string? text)
    {
        foreach (var pattern in Words(text).Select(word => "%" + Escape(word) + "%"))
        {
            // Every word has to be in the first or the last name.
            persons = persons.Where(p => EF.Functions.ILike(p.FirstName, pattern, "\\") || EF.Functions.ILike(p.LastName, pattern, "\\"));
        }

        return persons;
    }

    // The characters LIKE treats as wildcards are matched as themselves.
    private static string Escape(string word) => word.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
