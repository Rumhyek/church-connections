using ChurchConnections.Domain.Data;

namespace ChurchConnections.Domain.Import;

/// <summary>One Import: when it ran, who ran it, and what it changed.</summary>
public class ImportRun : IChurchScoped
{
    /// <summary>The run's identifier.</summary>
    public int Id { get; set; }

    /// <inheritdoc />
    public int ChurchId { get; set; }

    /// <summary>The Source system the export came from.</summary>
    public int SourceSystemId { get; set; }

    /// <summary>The Source system the export came from.</summary>
    public SourceSystem? SourceSystem { get; set; }

    /// <summary>When the Import was applied.</summary>
    public DateTimeOffset RanAt { get; set; }

    /// <summary>The Login that ran it.</summary>
    public int RanByLoginId { get; set; }

    /// <summary>The name of the file that was uploaded, or <see langword="null"/> for an Import recorded before names were kept. Only the name: the file's content is never stored.</summary>
    public string? FileName { get; set; }

    /// <summary>How many Persons were new.</summary>
    public int NewCount { get; set; }

    /// <summary>How many Persons changed.</summary>
    public int ChangedCount { get; set; }

    /// <summary>How many Persons were no longer present.</summary>
    public int NoLongerPresentCount { get; set; }
}
