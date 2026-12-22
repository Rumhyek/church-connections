namespace ChurchConnections.Web.Client.CareList;

/// <summary>
/// Where a meeting has got to in its agenda: which rows are decided, which are skipped, and which one is on screen. It is
/// page state and is never stored: reloading the page starts the walk again, while the Assignments it made stay. The
/// rules are those of the Care list spec: moving on goes to the next row, wrapping round, that is neither decided nor
/// skipped, and shows the finish when there is none.
/// </summary>
/// <remarks>Used by <see cref="CommitteeCareListMeeting"/>. It knows rows only by their keys, so it never reorders them.</remarks>
public sealed class AgendaWalk
{
    private readonly IReadOnlyList<string> keys;
    private readonly HashSet<string> decided = [];
    private readonly HashSet<string> skipped = [];

    /// <summary>Starts a walk at the first row.</summary>
    /// <param name="keys">The row keys in agenda order, fixed when the Care list is opened.</param>
    public AgendaWalk(IReadOnlyList<string> keys)
    {
        this.keys = keys;
        Current = keys.Count > 0 ? 0 : -1;
    }

    /// <summary>The position of the row on screen, or -1 when the finish is shown or the agenda is empty.</summary>
    public int Current { get; private set; }

    /// <summary>The number of rows on the agenda.</summary>
    public int Count => keys.Count;

    /// <summary>How many rows are decided.</summary>
    public int DecidedCount => keys.Count(decided.Contains);

    /// <summary>How many rows are skipped.</summary>
    public int SkippedCount => keys.Count(skipped.Contains);

    /// <summary>Whether every row is decided or skipped.</summary>
    public bool AllDone => keys.Count > 0 && keys.All(IsDone);

    /// <summary>Whether the finish is on screen.</summary>
    public bool AtFinish => Current < 0 && keys.Count > 0;

    /// <summary>The key of the row on screen, or <see langword="null"/>.</summary>
    public string? CurrentKey => Current >= 0 && Current < keys.Count ? keys[Current] : null;

    /// <summary>Whether a row is decided.</summary>
    /// <param name="key">The row.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    public bool IsDecided(string key) => decided.Contains(key);

    /// <summary>Whether a row is skipped.</summary>
    /// <param name="key">The row.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    public bool IsSkipped(string key) => skipped.Contains(key);

    /// <summary>Whether a row is decided or skipped.</summary>
    /// <param name="key">The row.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    public bool IsDone(string key) => decided.Contains(key) || skipped.Contains(key);

    /// <summary>Whether the row on screen is the only one left that is neither decided nor skipped, so Next reads "Finish".</summary>
    public bool IsLastPending => CurrentKey is { } current && keys.All(k => k == current || IsDone(k));

    /// <summary>A choice was made for a row: it is decided and no longer skipped. Stays where it is.</summary>
    /// <param name="key">The row.</param>
    public void Decide(string key)
    {
        decided.Add(key);
        skipped.Remove(key);
    }

    /// <summary>"No one yet": the row is no longer decided.</summary>
    /// <param name="key">The row.</param>
    public void Undecide(string key) => decided.Remove(key);

    /// <summary>Next: the row is decided unless it is skipped, then the walk moves on.</summary>
    /// <param name="key">The row on screen.</param>
    public void Next(string key)
    {
        if (!skipped.Contains(key))
        {
            decided.Add(key);
        }

        MoveOn();
    }

    /// <summary>Skip for now: the row is set aside without deciding it, then the walk moves on.</summary>
    /// <param name="key">The row on screen.</param>
    public void Skip(string key)
    {
        skipped.Add(key);
        decided.Remove(key);
        MoveOn();
    }

    /// <summary>Back: the previous row. From the finish, the last row.</summary>
    public void Back()
    {
        if (Current < 0)
        {
            Current = keys.Count - 1;
        }
        else if (Current > 0)
        {
            Current--;
        }
    }

    /// <summary>Takes a row out of order.</summary>
    /// <param name="index">The row's position.</param>
    public void Jump(int index) => Current = Math.Clamp(index, 0, Math.Max(0, keys.Count - 1));

    /// <summary>Goes to the first row after the one on screen that is neither decided nor skipped, wrapping round.</summary>
    /// <returns><see langword="true"/> if there was one.</returns>
    public bool GoToNextUndecided()
    {
        var next = NextUndecidedIndex();
        if (next < 0)
        {
            return false;
        }

        Current = next;
        return true;
    }

    /// <summary>The position of the next row that is neither decided nor skipped, or -1.</summary>
    /// <returns>The position.</returns>
    public int NextUndecidedIndex()
    {
        if (keys.Count == 0)
        {
            return -1;
        }

        var start = Current < 0 ? keys.Count - 1 : Current;
        for (var step = 1; step <= keys.Count; step++)
        {
            var index = (start + step) % keys.Count;
            if (!IsDone(keys[index]))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>"Go back to these": clears every skip and goes to the first row that was skipped.</summary>
    public void GoBackToSkipped()
    {
        var first = keys.ToList().FindIndex(skipped.Contains);
        skipped.Clear();
        if (first >= 0)
        {
            Current = first;
        }
    }

    /// <summary>"Start again from the top": the first row, keeping decisions.</summary>
    public void StartAgain() => Current = keys.Count > 0 ? 0 : -1;

    /// <summary>"See the summary": the finish, from a row looked at again once everything is done.</summary>
    public void ShowFinish() => Current = -1;

    private void MoveOn() => Current = NextUndecidedIndex();
}
