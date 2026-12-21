namespace ChurchConnections.Tests.Solution;

/// <summary>Finds files in the repository, so a test can read the solution's own structure.</summary>
internal static class RepositoryFiles
{
    public static string Root { get; } = FindRoot();

    public static string Path(params string[] parts) => System.IO.Path.Combine([Root, .. parts]);

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(System.IO.Path.Combine(directory.FullName, "ChurchConnections.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ChurchConnections.slnx was not found above the test output folder.");
    }

    /// <summary>Every file with the given extension under <c>src</c>, leaving out build output.</summary>
    public static IEnumerable<string> SourceFiles(string extension) =>
        Directory.EnumerateFiles(Path("src"), "*" + extension, SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{System.IO.Path.DirectorySeparatorChar}obj{System.IO.Path.DirectorySeparatorChar}")
                        && !file.Contains($"{System.IO.Path.DirectorySeparatorChar}bin{System.IO.Path.DirectorySeparatorChar}"));
}
