namespace ChurchConnections.Domain.Settings;

/// <summary>An allowed range for one Fine tuning value: whole numbers from <paramref name="Lowest"/> to <paramref name="Highest"/>, a <paramref name="Step"/> apart.</summary>
/// <param name="Lowest">The smallest allowed value.</param>
/// <param name="Highest">The largest allowed value.</param>
/// <param name="Step">The distance between allowed values, counted from <paramref name="Lowest"/>.</param>
public sealed record FineTuningRange(int Lowest, int Highest, int Step = 1);

/// <summary>
/// The limit of every Fine tuning value, chosen so that no value can switch a feature off or flood a list by accident.
/// The database repeats them as check constraints.
/// </summary>
/// <remarks>See <see cref="FineTuningValues"/>, which validates against them.</remarks>
public static class FineTuningLimits
{
    /// <summary>5% to 50%, in steps of 5.</summary>
    public static FineTuningRange DueSoonSharePercent { get; } = new(5, 50, 5);

    /// <summary>0 to 14 days.</summary>
    public static FineTuningRange DueSoonFewestDays { get; } = new(0, 14);

    /// <summary>7 to 90 days.</summary>
    public static FineTuningRange DueSoonMostDays { get; } = new(7, 90);

    /// <summary>2 to 6 Caregivers.</summary>
    public static FineTuningRange SmallSetMostCaregivers { get; } = new(2, 6);

    /// <summary>0 to 60 days.</summary>
    public static FineTuningRange CircumstanceReviewLeadDays { get; } = new(0, 60);

    /// <summary>5 to 200 Connections.</summary>
    public static FineTuningRange InsightsMinimumConnectionsWithMood { get; } = new(5, 200);

    /// <summary>10% to 200%, in steps of 10.</summary>
    public static FineTuningRange InsightsLittleLatePercent { get; } = new(10, 200, 10);

    /// <summary>Fixed at 3 for now.</summary>
    public static FineTuningRange ContinuityWindowConnections { get; } = new(3, 3);
}
