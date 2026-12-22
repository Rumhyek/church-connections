namespace ChurchConnections.Abstractions.Settings;

/// <summary>Says what a change to a Rule would do, without saving anything. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>PreviewRuleService</c>, over the rules module's coverage functions.</remarks>
public interface IPreviewRuleService
{
    /// <summary>Previews a draft: its sentence, whom it would cover, who would become Uncovered or covered, and what is missing.</summary>
    /// <param name="draft">The draft, new or changed.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The preview. Nothing is saved.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<RulePreview> PreviewAsync(RuleDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Previews retiring a saved Rule: the same calculation with the Rule left out.</summary>
    /// <param name="ruleId">The Rule.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The preview, or <see langword="null"/> when there is no such Rule in use.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<RuleRetirePreview?> PreviewRetireAsync(int ruleId, CancellationToken cancellationToken = default);
}
