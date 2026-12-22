namespace ChurchConnections.Abstractions.Settings;

/// <summary>One number of a Fine tuning entry and the range it may take.</summary>
/// <param name="Label">What the number is, for the form's field: "Share of the Interval".</param>
/// <param name="Unit">The unit written after the number: "%", "days", "Caregivers" or "Connections".</param>
/// <param name="Lowest">The smallest allowed value.</param>
/// <param name="Highest">The largest allowed value.</param>
/// <param name="Step">The distance between allowed values, counted from <paramref name="Lowest"/>.</param>
/// <param name="Default">The number a church that never changed it has.</param>
/// <param name="Current">The church's number now.</param>
public sealed record FineTuningNumber(string Label, string Unit, int Lowest, int Highest, int Step, int Default, int Current)
{
    /// <summary>The range in words, for the form and its messages: "5% to 50%, in steps of 5".</summary>
    public string RangeText => $"{(Unit == "%" ? $"{Lowest}%" : $"{Lowest}")} to {Show(Highest)}{(Step > 1 ? $", in steps of {Step}" : "")}";

    /// <summary>Writes a number with its unit: "25%" or "30 days".</summary>
    /// <param name="value">The number.</param>
    /// <returns>The number and unit.</returns>
    public string Show(int value) => Unit == "%" ? $"{value}%" : $"{value} {Unit}";
}

/// <summary>
/// One Fine tuning value of the church as the section shows it: its sentence with the current number in it, its default,
/// its limits, and whether it differs from the default. The Due soon entry holds three numbers, edited and saved together.
/// </summary>
/// <param name="Key">One of <see cref="FineTuningKeys"/>.</param>
/// <param name="Title">A short name for the entry, used for its heading and for the form's group: "When Due soon begins".</param>
/// <param name="Numbers">The numbers with their limits, in the order a save takes them.</param>
/// <param name="CanEdit"><see langword="false"/> for the Continuity window, which is fixed for now and has no Edit.</param>
/// <param name="IsChanged">Whether any number differs from its default.</param>
/// <param name="Sentence">What the value does, with the current numbers in it.</param>
/// <param name="DefaultSentence">The same sentence with the defaults in it, shown beside "Default".</param>
/// <param name="Affects">One sentence on where the value shows: "Affects the Care list, My visits, Home and the Care sheet."</param>
/// <param name="Note">An extra line, such as why the Continuity window is fixed, or <see langword="null"/>.</param>
/// <remarks>Read by <see cref="IGetFineTuningService"/>; the sentence is composed in Domain so every page states a value the same way.</remarks>
public sealed record FineTuningEntry(
    string Key,
    string Title,
    IReadOnlyList<FineTuningNumber> Numbers,
    bool CanEdit,
    bool IsChanged,
    string Sentence,
    string DefaultSentence,
    string Affects,
    string? Note);
