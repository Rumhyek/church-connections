using ChurchConnections.Web.Access;

namespace ChurchConnections.Tests.Solution;

/// <summary>The address a person returns to after signing in stays inside the application.</summary>
public class ReturnAddressTests
{
    [Theory]
    [InlineData("/care-list?team=2", "/care-list?team=2")]
    [InlineData("/", "/")]
    [InlineData("/people/12", "/people/12")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("https://elsewhere.example/", "/")]
    [InlineData("//elsewhere.example", "/")]
    [InlineData("/\\elsewhere.example", "/")]
    [InlineData("care-list", "/")]
    public void Only_a_path_inside_the_application_is_returned_to(string? asked, string expected) =>
        Assert.Equal(expected, LocalUrl.Safe(asked));
}
