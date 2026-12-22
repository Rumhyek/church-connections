using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Domain.RulesModule;

/// <summary>
/// Which temporary Circumstances are up for review. Being up for review changes nothing else: the Circumstance stays in
/// force and its Rules keep covering the Person until a leader ends it, so care never stops silently.
/// </summary>
public static class CircumstanceReviews
{
    /// <summary>
    /// Gets the temporary Circumstances in force whose review date is within the Fine tuning lead time, or has passed. One
    /// stays on the list after its review date until a leader ends it or sets a new review date. An ongoing, ended or
    /// not yet started Circumstance is never listed.
    /// </summary>
    /// <param name="snapshot">The church's data.</param>
    /// <param name="fineTuning">The church's Fine tuning values: the lead time is used here.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <returns>The Circumstances, soonest review date first, ties by Circumstance identifier.</returns>
    public static IReadOnlyList<CircumstanceReview> UpForReview(CareSnapshot snapshot, FineTuningValues fineTuning, DateOnly today)
    {
        var livePersons = snapshot.Persons.Where(p => !p.IsDeleted).Select(p => p.Id).ToHashSet();
        return snapshot.Circumstances
            .Where(c => c.ReviewDate is not null && CareIndex.InForce(c, today) && livePersons.Contains(c.PersonId))
            .Where(c => today >= c.ReviewDate!.Value.AddDays(-fineTuning.CircumstanceReviewLeadDays))
            .OrderBy(c => c.ReviewDate).ThenBy(c => c.Id)
            .Select(c => new CircumstanceReview(c.Id, c.PersonId, c.ReviewDate!.Value, c.ReviewDate.Value.DayNumber - today.DayNumber))
            .ToList();
    }

    /// <summary>
    /// Gets the review date a temporary Circumstance has after it is extended: the type's default review period added to
    /// its current review date, or to today when that date has already passed, so an extension never lands in the past.
    /// </summary>
    /// <param name="reviewDate">The current review date.</param>
    /// <param name="today">The day to treat as today.</param>
    /// <param name="extendDays">The number of days to add: the type's default review period.</param>
    /// <returns>The new review date.</returns>
    public static DateOnly ExtendedReviewDate(DateOnly reviewDate, DateOnly today, int extendDays) =>
        (reviewDate > today ? reviewDate : today).AddDays(extendDays);
}
