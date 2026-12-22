using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Makes the <see cref="FieldAccessScope"/> a read Service passes what it loaded through. A Service that builds a Care
/// sheet asks for <see cref="FieldContext.Print"/>; the others ask for <see cref="FieldContext.Screen"/>.
/// </summary>
/// <remarks>Implemented by <see cref="GetFieldAccessProcessor"/>.</remarks>
public interface IGetFieldAccessProcessor
{
    /// <summary>Gets the current Login's field privacy for a read.</summary>
    /// <param name="context">Screen or print.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The scope.</returns>
    /// <exception cref="NotPermittedException">There is no current Login.</exception>
    Task<FieldAccessScope> GetAsync(FieldContext context, CancellationToken cancellationToken = default);
}
