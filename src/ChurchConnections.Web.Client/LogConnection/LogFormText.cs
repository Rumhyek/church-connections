using ChurchConnections.Abstractions.LogConnection;

namespace ChurchConnections.Web.Client.LogConnection;

/// <summary>The words the Log form composes from what was chosen: the Save button and the confirmation.</summary>
public static class LogFormText
{
    /// <summary>
    /// Says who a Connection is with: "the [name] household" when every member is included, the Visitee's full name when
    /// alone, otherwise first names joined with "and".
    /// </summary>
    /// <param name="visitee">The Visitee.</param>
    /// <param name="others">The other members of the Household.</param>
    /// <param name="includedIds">Which of the others are included.</param>
    /// <returns>The phrase.</returns>
    public static string Who(LogVisitee visitee, IReadOnlyList<LogVisitee> others, ISet<int> includedIds)
    {
        var with = others.Where(o => includedIds.Contains(o.PersonId)).ToList();
        if (others.Count > 0 && with.Count == others.Count)
        {
            return $"the {visitee.HouseholdName} household";
        }

        if (with.Count == 0)
        {
            return visitee.FullName;
        }

        var names = new[] { visitee }.Concat(with).Select(p => p.FirstName).ToList();
        return string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];
    }

    /// <summary>The Outcome in lower case before the Kind, or nothing for Completed: "attempted Call".</summary>
    /// <param name="outcome">The Outcome.</param>
    /// <param name="kindName">The Kind's name.</param>
    /// <returns>The phrase.</returns>
    public static string KindPhrase(Outcome outcome, string kindName) =>
        outcome == Outcome.Completed ? kindName : $"{outcome.ToString().ToLowerInvariant()} {kindName}";

    /// <summary>The label of the Save button.</summary>
    /// <param name="outcome">The Outcome.</param>
    /// <param name="kindName">The Kind's name.</param>
    /// <param name="who">From <see cref="Who"/>.</param>
    /// <returns>For example "Save Visit with the Pellworth household" or "Save attempted Call with Mabel Quarry".</returns>
    public static string SaveLabel(Outcome outcome, string kindName, string who) => $"Save {KindPhrase(outcome, kindName)} with {who}";

    /// <summary>The initials shown in a Visitee's circle.</summary>
    /// <param name="fullName">The Person's full name.</param>
    /// <returns>The first letters of the first and last words.</returns>
    public static string Initials(string fullName)
    {
        var words = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0 ? "" : words.Length == 1 ? words[0][..1] : words[0][..1] + words[^1][..1];
    }
}
