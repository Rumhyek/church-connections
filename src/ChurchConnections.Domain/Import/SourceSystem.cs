using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Import;

/// <summary>The system that is master for the directory, for example ShelbyNext Membership.</summary>
public class SourceSystem : IChurchScoped
{
    /// <summary>The Source system's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Source system's name.</summary>
    public required string Name { get; set; }
}
