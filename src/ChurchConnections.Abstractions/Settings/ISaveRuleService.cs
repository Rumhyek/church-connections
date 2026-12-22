namespace ChurchConnections.Abstractions.Settings;

/// <summary>Saves a new or changed Rule. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>SaveRuleService</c>. The change is audited.</remarks>
public interface ISaveRuleService
{
    /// <summary>
    /// Validates and saves a draft. A new Rule takes effect on the day it is saved. A Rule that covers nobody, or that
    /// would leave someone Uncovered, is still saved: the preview warns and the decision is the Admin's.
    /// </summary>
    /// <param name="draft">The draft.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The saved Rule's identifier, or the problems that stopped it, with nothing changed.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<SaveRuleResult> SaveAsync(RuleDraft draft, CancellationToken cancellationToken = default);
}
