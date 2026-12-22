using System.Globalization;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Web.Client.Settings;

/// <summary>The small pieces of wording and parsing the Fine tuning section uses. The sentences themselves come from Domain.</summary>
public static class FineTuningWords
{
    /// <summary>Writes an entry's defaults in a line: "25%, 2 days, 30 days".</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The defaults, with their units, separated by commas.</returns>
    public static string DefaultNumbers(FineTuningEntry entry) => string.Join(", ", entry.Numbers.Select(n => n.Show(n.Default)));

    /// <summary>Reads what an Admin typed as a whole number.</summary>
    /// <param name="text">The text in the field.</param>
    /// <param name="number">The number when the text is one.</param>
    /// <returns><see langword="false"/> for a blank or anything that is not a whole number; nothing is rounded.</returns>
    public static bool TryParse(string? text, out int number) =>
        int.TryParse(text?.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number);

    /// <summary>The message under a field whose text is not a whole number, naming the range.</summary>
    /// <param name="number">The number the field holds.</param>
    /// <returns>The message.</returns>
    public static string NotAWholeNumber(FineTuningNumber number) => $"{number.Label}: enter a whole number from {number.RangeText}.";

    /// <summary>Moves a number one step up or down, stopping at its limits.</summary>
    /// <param name="number">The number and its limits.</param>
    /// <param name="from">The value to step from.</param>
    /// <param name="direction">1 for up, -1 for down.</param>
    /// <returns>The new value, never outside the limits and always on a step.</returns>
    public static int Step(FineTuningNumber number, int from, int direction)
    {
        var onStep = number.Lowest + ((from - number.Lowest) / number.Step) * number.Step;
        if (from < number.Lowest || from > number.Highest)
        {
            return from < number.Lowest ? number.Lowest : number.Highest;
        }

        var next = direction > 0 ? onStep + number.Step : (onStep == from ? onStep - number.Step : onStep);
        return Math.Clamp(next, number.Lowest, number.Highest);
    }
}
