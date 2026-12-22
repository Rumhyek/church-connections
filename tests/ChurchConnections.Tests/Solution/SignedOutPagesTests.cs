namespace ChurchConnections.Tests.Solution;

/// <summary>
/// The pages a signed-out visitor must be able to see. Every other page needs a signed-in Login (the fallback policy in
/// Program.cs), so each of these opts out with [AllowAnonymous] and draws outside the shell, whose bar, footer and Log
/// dialog need a Login. The error page is one of them: an error on the sign-in page itself would otherwise send the
/// visitor back to sign in, in a loop.
/// </summary>
public class SignedOutPagesTests
{
    public static TheoryData<string> SignedOutPages() => new()
    {
        "src/ChurchConnections.Web/Access/SignInPage.razor",
        "src/ChurchConnections.Web/Access/SignInCodePage.razor",
        "src/ChurchConnections.Web/Access/SignedOutPage.razor",
        "src/ChurchConnections.Web/Layout/ErrorPage.razor",
    };

    [Theory]
    [MemberData(nameof(SignedOutPages))]
    public void Page_is_open_without_signing_in(string relativePath) =>
        Assert.Contains("@attribute [AllowAnonymous]", File.ReadAllText(RepositoryFiles.Path(relativePath.Split('/'))));

    [Theory]
    [MemberData(nameof(SignedOutPages))]
    public void Page_draws_outside_the_shell(string relativePath) =>
        Assert.Contains("@layout SignInLayout", File.ReadAllText(RepositoryFiles.Path(relativePath.Split('/'))));
}
