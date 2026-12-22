namespace ChurchConnections.Abstractions.People;

/// <summary>
/// The one rule for searching by name: what was typed is split into words, and every word must be found, in any letter
/// case, anywhere in the name. The database searches (the People page, the Log form's Visitee search) apply it in SQL
/// through <c>PersonNameSearch</c> in Domain, which takes its words from here; a page that searches a list it already
/// holds (the Households page) applies it here, so the two can never disagree.
/// </summary>
public static class PersonNameWords
{
    /// <summary>Splits what was typed into the words to look for.</summary>
    /// <param name="text">What was typed. May be <see langword="null"/>.</param>
    /// <returns>The words. Empty when nothing searchable was typed.</returns>
    public static IReadOnlyList<string> Split(string? text) =>
        (text ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Whether every word of what was typed is somewhere in a name.</summary>
    /// <param name="name">The name, or the names joined by a space.</param>
    /// <param name="text">What was typed. Nothing typed matches every name.</param>
    /// <returns>Whether the name matches.</returns>
    public static bool Matches(string name, string? text) =>
        Split(text).All(word => name.Contains(word, StringComparison.OrdinalIgnoreCase));
}
