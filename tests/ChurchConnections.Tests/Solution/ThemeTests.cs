using System.Text.RegularExpressions;

namespace ChurchConnections.Tests.Solution;

/// <summary>Keeps the look of the application coming from the theme and nowhere else (docs/design.md).</summary>
public partial class ThemeTests
{
    [Fact]
    public void Served_theme_is_the_theme_in_the_design_docs_unchanged()
    {
        var source = File.ReadAllText(RepositoryFiles.Path("docs", "design", "theme.css"));
        var served = File.ReadAllText(RepositoryFiles.Path("src", "ChurchConnections.Web", "wwwroot", "theme.css"));

        Assert.Equal(source, served);
    }

    public static TheoryData<string> Stylesheets()
    {
        var data = new TheoryData<string>();
        foreach (var file in RepositoryFiles.SourceFiles(".css").Where(f => !f.EndsWith("theme.css")))
        {
            data.Add(System.IO.Path.GetRelativePath(RepositoryFiles.Root, file));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Stylesheets))]
    public void Stylesheet_has_no_literal_color_font_size_or_spacing(string relativePath)
    {
        var css = StripComments(File.ReadAllText(RepositoryFiles.Path(relativePath)));

        Assert.DoesNotMatch(HexColor(), css);
        Assert.DoesNotMatch(FunctionColor(), css);
        Assert.DoesNotMatch(LiteralFontSize(), css);
        Assert.DoesNotMatch(LiteralSpacing(), css);
    }

    [Fact]
    public void Components_draw_with_theme_variables_and_not_literal_colors()
    {
        foreach (var file in RepositoryFiles.SourceFiles(".razor"))
        {
            Assert.DoesNotMatch(HexColor(), File.ReadAllText(file));
        }
    }

    [Fact]
    public void No_utility_framework_is_used()
    {
        foreach (var file in RepositoryFiles.SourceFiles(".csproj").Concat(RepositoryFiles.SourceFiles(".razor")))
        {
            Assert.DoesNotContain("tailwind", File.ReadAllText(file), StringComparison.OrdinalIgnoreCase);
        }
    }

    private static string StripComments(string css) => Regex.Replace(css, @"/\*.*?\*/", "", RegexOptions.Singleline);

    // A hex color is a value in a declaration (after a colon), not an id selector such as #blazor-error-ui.
    [GeneratedRegex(@":[^;{}]*#[0-9a-fA-F]{3,8}\b|=""#[0-9a-fA-F]{3,8}""")]
    private static partial Regex HexColor();

    [GeneratedRegex(@"\b(rgb|rgba|hsl|hsla)\(")]
    private static partial Regex FunctionColor();

    [GeneratedRegex(@"font-size:\s*[^;]*\d(px|rem|em)\b")]
    private static partial Regex LiteralFontSize();

    [GeneratedRegex(@"\b(padding|margin|gap)(-[a-z]+)?:\s*[^;]*[1-9]\d*(\.\d+)?(px|rem|em)\b")]
    private static partial Regex LiteralSpacing();
}
