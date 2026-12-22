namespace ChurchConnections.Abstractions.Settings;

/// <summary>The pictures and colors a new Kind's mark may be given.</summary>
/// <param name="Pictures">The fixed set of pictures.</param>
/// <param name="Colors">The fixed set of colors, each kept apart from the state colors.</param>
public sealed record KindMarkChoices(IReadOnlyList<KindPicture> Pictures, IReadOnlyList<KindColor> Colors);

/// <summary>Gets what the Add form offers for a new Kind's mark. Admin only.</summary>
/// <remarks>
/// Implemented in Domain by <c>GetKindMarkChoicesService</c>. The sets are the enums <see cref="KindPicture"/> and
/// <see cref="KindColor"/>, fixed by the design: an Admin chooses from them and cannot add one.
/// </remarks>
public interface IGetKindMarkChoicesService
{
    /// <summary>Gets the pictures and the colors.</summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <returns>Every value of both sets.</returns>
    /// <exception cref="NotPermittedException">The current Login is not an Admin.</exception>
    Task<KindMarkChoices> GetAsync(CancellationToken cancellationToken = default);
}
