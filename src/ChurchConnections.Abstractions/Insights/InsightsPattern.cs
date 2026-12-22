namespace ChurchConnections.Abstractions.Insights;

/// <summary>
/// A group Insights compares: a pattern of Continuity people experienced, or an Interval actually achieved. These are
/// what happened, not what a Rule asks for. Never stored.
/// </summary>
public enum InsightsPattern
{
    /// <summary>Continuity: one Caregiver made all of the last few Connections (3 by default).</summary>
    SameCaregiver = 1,

    /// <summary>Continuity: a few Caregivers with someone repeating.</summary>
    SmallSet = 2,

    /// <summary>Continuity: every one of the last few Connections was by a different Caregiver.</summary>
    Rotating = 3,

    /// <summary>Interval: the Connection was not late at all.</summary>
    OnTime = 4,

    /// <summary>Interval: the Connection was late by up to the Fine tuning share of an Interval (half by default).</summary>
    LittleLate = 5,

    /// <summary>Interval: the Connection was later than that.</summary>
    VeryLate = 6,
}
