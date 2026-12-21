using System.Xml.Linq;

namespace ChurchConnections.Tests.Solution;

/// <summary>
/// Keeps the five projects referencing each other exactly as docs/architecture.md says. An interactive component can
/// reach the database only through a reference, so these are what let a component move to WebAssembly later.
/// </summary>
public class ProjectReferenceTests
{
    public static TheoryData<string, string[]> Expected => new()
    {
        { "src/ChurchConnections.Abstractions", [] },
        { "src/ChurchConnections.Domain", ["ChurchConnections.Abstractions"] },
        { "src/ChurchConnections.Web.Client", ["ChurchConnections.Abstractions"] },
        { "src/ChurchConnections.Web", ["ChurchConnections.Abstractions", "ChurchConnections.Domain", "ChurchConnections.Web.Client"] },
        { "tests/ChurchConnections.Tests", ["ChurchConnections.Abstractions", "ChurchConnections.Domain", "ChurchConnections.Web", "ChurchConnections.Web.Client"] },
    };

    [Theory]
    [MemberData(nameof(Expected))]
    public void Project_references_only_what_the_architecture_allows(string folder, string[] expected)
    {
        var name = System.IO.Path.GetFileName(folder);
        var project = XDocument.Load(RepositoryFiles.Path(folder, name + ".csproj"));

        var actual = project.Descendants("ProjectReference")
            .Select(reference => System.IO.Path.GetFileNameWithoutExtension(WithForwardSlashes((string)reference.Attribute("Include")!)))
            .Order()
            .ToArray();

        Assert.Equal(expected.Order().ToArray(), actual);
    }

    // A csproj written on Windows uses backslashes, which are not separators in System.IO.Path on Linux.
    private static string WithForwardSlashes(string path) => path.Replace('\\', '/');

    [Fact]
    public void Every_project_is_in_the_solution()
    {
        var solution = File.ReadAllText(RepositoryFiles.Path("ChurchConnections.slnx"));

        foreach (var (folder, _) in Expected.Select(row => ((string)row[0], row[1])))
        {
            Assert.Contains(folder + "/" + System.IO.Path.GetFileName(folder) + ".csproj", solution);
        }
    }
}
