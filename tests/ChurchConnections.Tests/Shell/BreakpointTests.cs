using System.Text.RegularExpressions;
using ChurchConnections.Tests.Solution;
using ChurchConnections.Web.Client.Shell;

namespace ChurchConnections.Tests.Shell;

public partial class BreakpointTests
{
    [Fact]
    public void Every_width_a_stylesheet_switches_at_is_one_the_Breakpoints_class_states()
    {
        int[] stated =
        [
            Breakpoints.PhoneMaxWidth,
            Breakpoints.MiddleMaxWidth,
            Breakpoints.LogDialogMinWidth,
            Breakpoints.SettingsTwoColumnMinWidth,
            Breakpoints.TimelinesCardBesideMinWidth,
            Breakpoints.InsightsCardBesideMinWidth,
        ];

        foreach (var file in RepositoryFiles.SourceFiles(".css"))
        {
            foreach (Match match in MediaWidth().Matches(File.ReadAllText(file)))
            {
                var width = int.Parse(match.Groups[1].Value);
                Assert.True(stated.Contains(width), $"{file} switches at {width}px, which Breakpoints.cs does not state.");
            }
        }
    }

    [GeneratedRegex(@"@media[^{]*\((?:max|min)-width:\s*(\d+)px\)")]
    private static partial Regex MediaWidth();
}
