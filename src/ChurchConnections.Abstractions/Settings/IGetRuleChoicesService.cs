namespace ChurchConnections.Abstractions.Settings;

/// <summary>Gets what the Rule editor offers for each part of the sentence. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>GetRuleChoicesService</c>.</remarks>
public interface IGetRuleChoicesService
{
    /// <summary>Gets the choices.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The choices.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<RuleChoices> GetAsync(CancellationToken cancellationToken = default);
}
