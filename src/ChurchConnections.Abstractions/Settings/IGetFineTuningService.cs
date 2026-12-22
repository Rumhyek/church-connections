namespace ChurchConnections.Abstractions.Settings;

/// <summary>Reads the six Fine tuning entries of the church. Admin only.</summary>
/// <remarks>Implemented in Domain by <c>GetFineTuningService</c>. Changed by <see cref="ISaveFineTuningService"/>; asked what a change would do by <see cref="IPreviewFineTuningChangeService"/>.</remarks>
public interface IGetFineTuningService
{
    /// <summary>Gets the six entries in order, each with the church's number, its default, its limits and its sentence.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>The entries, in the order of <see cref="FineTuningKeys.All"/>.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<IReadOnlyList<FineTuningEntry>> GetAsync(CancellationToken cancellationToken = default);
}
