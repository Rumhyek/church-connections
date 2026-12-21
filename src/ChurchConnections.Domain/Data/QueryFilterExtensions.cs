using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Data;

/// <summary>
/// The only sanctioned ways to lift one of the context's global query filters. The two filters are independent, so a
/// read that shows history never lifts the church filter by accident (ADR 0008, ADR 0009).
/// </summary>
public static class QueryFilterExtensions
{
    /// <summary>The name of the church filter on every <see cref="IChurchScoped"/> entity.</summary>
    public const string ChurchFilter = "Church";

    /// <summary>The name of the soft-delete filter on every <see cref="ISoftDeletable"/> entity.</summary>
    public const string SoftDeleteFilter = "SoftDelete";

    /// <summary>
    /// Lifts the soft-delete filter for the whole query, so deleted rows are returned and a record whose Kind, Reason,
    /// Team or Person was later deleted still reads as written. The church filter still applies.
    /// </summary>
    /// <remarks>
    /// The filter is lifted for every entity in the query, including the root. A history read that must not return
    /// deleted rows of the root adds its own <c>!IsDeleted</c> test. Without this, a required navigation to a deleted
    /// row removes the record that refers to it from the result.
    /// </remarks>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="query">The query.</param>
    /// <returns>The query with deleted rows included.</returns>
    public static IQueryable<T> IncludingDeleted<T>(this IQueryable<T> query)
        where T : class => query.IgnoreQueryFilters([SoftDeleteFilter]);

    /// <summary>
    /// Lifts the church filter, so rows of every church are returned. Bypassing the filter is a cross-church data
    /// leak unless the caller has a reason, so the reason is a required argument and must be written at the call site.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="query">The query.</param>
    /// <param name="reason">Why this read may see other churches' rows. Not used at run time; it is the comment ADR 0008 requires.</param>
    /// <returns>The query across every church.</returns>
    public static IQueryable<T> AcrossChurches<T>(this IQueryable<T> query, string reason)
        where T : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        return query.IgnoreQueryFilters([ChurchFilter]);
    }
}
