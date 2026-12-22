namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// Says which fields the current Login may see, so a component can decide what to draw. It answers from the same
/// settings and the same step that redact data on the way out of every read Service, so it never disagrees with them.
/// </summary>
/// <remarks>
/// Implemented in Domain by <c>GetFieldVisibilityService</c>. A Coordinator may see more for Persons on the Teams they
/// coordinate, so the answer can be asked for one Person.
/// </remarks>
public interface IGetFieldVisibilityService
{
    /// <summary>Gets what the current Login may see.</summary>
    /// <param name="context">Screen or print.</param>
    /// <param name="personId">The Person the answer is wanted for, or <see langword="null"/> for the answer that follows the Role alone.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The visibility.</returns>
    /// <exception cref="NotPermittedException">There is no current Login.</exception>
    Task<FieldVisibility> GetAsync(FieldContext context, int? personId = null, CancellationToken cancellationToken = default);
}
