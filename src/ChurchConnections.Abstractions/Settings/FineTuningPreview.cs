namespace ChurchConnections.Abstractions.Settings;

/// <summary>What a proposed Fine tuning change would read as and do, without saving anything.</summary>
/// <param name="Sentence">The entry's sentence as it would read with the proposed numbers, or <see langword="null"/> when they are not allowed.</param>
/// <param name="Problems">Why the numbers cannot be saved, each naming the range. Empty when they can.</param>
/// <param name="EffectLine">What the change would do today, in counts only ("With this, 6 more Households would show as Due soon today."), or <see langword="null"/> when no line is worked out for the entry or the numbers are not allowed. It is advice and never stops a save.</param>
/// <param name="Caution">A reminder to show beside the form, such as that small numbers mislead on Insights, or <see langword="null"/>.</param>
/// <remarks>Returned by <see cref="IPreviewFineTuningChangeService"/>.</remarks>
public sealed record FineTuningPreview(string? Sentence, IReadOnlyList<string> Problems, string? EffectLine, string? Caution);
