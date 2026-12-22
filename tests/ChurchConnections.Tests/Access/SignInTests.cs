using ChurchConnections.Tests.Data;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Access;

/// <summary>Requesting and verifying a sign-in code, through the two anonymous Services the sign-in pages call.</summary>
public class SignInTests : AccessTest
{
    private async Task<(TestChurch Church, int LoginId)> ChurchWithViewerAsync(string email = "viewer@example.org")
    {
        var church = await NewChurchAsync();
        var loginId = await AddLoginAsync(church, email);
        return (church, loginId);
    }


    private async Task<string> RequestCodeAsync(string email)
    {
        var before = Email.Sent.Count;
        await AsNobody().GetRequiredService<IRequestSignInCodeService>().RequestAsync(email);
        Assert.Equal(before + 1, Email.Sent.Count);
        return Email.Sent[^1].Code!;
    }

    private Task<VerifySignInCodeResult> VerifyAsync(string email, string code) =>
        AsNobody().GetRequiredService<IVerifySignInCodeService>().VerifyAsync(email, code);

    private static string Other(string code) => code == "000000" ? "000001" : "000000";

    [Fact]
    public async Task A_known_email_gets_one_message_with_a_six_digit_code_and_no_link()
    {
        await ChurchWithViewerAsync();

        await AsNobody().GetRequiredService<IRequestSignInCodeService>().RequestAsync("viewer@example.org");

        var message = Assert.Single(Email.Sent);
        Assert.Equal(EmailKind.SignInCode, message.Kind);
        Assert.Equal("viewer@example.org", message.To);
        Assert.Matches("^[0-9]{6}$", message.Code!);
        Assert.Equal(TimeSpan.FromMinutes(10), message.CodeLifetime);
        Assert.Null(message.SignInAddress);
    }

    [Fact]
    public async Task An_unknown_email_sends_nothing_and_answers_the_same_as_a_known_one()
    {
        await ChurchWithViewerAsync();
        var requests = AsNobody().GetRequiredService<IRequestSignInCodeService>();

        var known = await requests.RequestAsync("viewer@example.org");
        var unknown = await requests.RequestAsync("nobody@example.org");

        Assert.Single(Email.Sent);
        Assert.Equal(known, unknown);
    }

    [Fact]
    public async Task A_removed_Logins_email_sends_nothing_and_answers_the_same()
    {
        var (church, loginId) = await ChurchWithViewerAsync();
        await using (var context = church.Context())
        {
            (await context.Logins.SingleAsync(l => l.Id == loginId)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var result = await AsNobody().GetRequiredService<IRequestSignInCodeService>().RequestAsync("viewer@example.org");

        Assert.Empty(Email.Sent);
        Assert.Equal(new RequestSignInCodeResult(10, 60), result);
    }

    [Fact]
    public async Task A_second_request_inside_the_resend_wait_sends_nothing_more_and_one_after_it_does()
    {
        await ChurchWithViewerAsync();
        var requests = AsNobody().GetRequiredService<IRequestSignInCodeService>();

        await requests.RequestAsync("viewer@example.org");
        Clock.Advance(TimeSpan.FromSeconds(59));
        await requests.RequestAsync("viewer@example.org");
        Assert.Single(Email.Sent);

        Clock.Advance(TimeSpan.FromSeconds(2));
        await requests.RequestAsync("viewer@example.org");
        Assert.Equal(2, Email.Sent.Count);
    }

    [Fact]
    public async Task Email_matching_ignores_case()
    {
        await ChurchWithViewerAsync();

        var code = await RequestCodeAsync("  Viewer@Example.ORG ");
        var result = await VerifyAsync("VIEWER@example.org", code);

        Assert.Equal(SignInCodeOutcome.Succeeded, result.Outcome);
    }

    [Fact]
    public async Task The_right_code_succeeds_with_the_Login_and_records_the_sign_in_time()
    {
        var (church, loginId) = await ChurchWithViewerAsync();
        var code = await RequestCodeAsync("viewer@example.org");
        Clock.Advance(TimeSpan.FromMinutes(2));

        var result = await VerifyAsync("viewer@example.org", code);

        Assert.Equal(SignInCodeOutcome.Succeeded, result.Outcome);
        Assert.Equal(loginId, result.LoginId);
        Assert.Equal(church.Id, result.ChurchId);
        Assert.False(string.IsNullOrEmpty(result.SessionStamp));
        await using var context = church.Context();
        Assert.Equal(Clock.GetUtcNow(), (await context.Logins.SingleAsync(l => l.Id == loginId)).LastSignedInAt);
    }

    [Fact]
    public async Task A_wrong_code_is_the_wrong_code_failure_and_the_right_one_still_works()
    {
        await ChurchWithViewerAsync();
        var code = await RequestCodeAsync("viewer@example.org");

        var wrong = await VerifyAsync("viewer@example.org", Other(code));
        var right = await VerifyAsync("viewer@example.org", code);

        Assert.Equal(SignInCodeOutcome.WrongCode, wrong.Outcome);
        Assert.Equal(SignInCodeOutcome.Succeeded, right.Outcome);
    }

    [Fact]
    public async Task The_right_code_a_second_time_is_refused()
    {
        await ChurchWithViewerAsync();
        var code = await RequestCodeAsync("viewer@example.org");
        await VerifyAsync("viewer@example.org", code);

        var again = await VerifyAsync("viewer@example.org", code);

        Assert.NotEqual(SignInCodeOutcome.Succeeded, again.Outcome);
        Assert.Null(again.LoginId);
    }

    [Fact]
    public async Task A_code_works_just_inside_ten_minutes_and_has_expired_just_after()
    {
        await ChurchWithViewerAsync();
        var code = await RequestCodeAsync("viewer@example.org");
        Clock.Advance(TimeSpan.FromMinutes(10));
        var inside = await VerifyAsync("viewer@example.org", code);

        Clock.Advance(TimeSpan.FromMinutes(30));
        var second = await RequestCodeAsync("viewer@example.org");
        Clock.Advance(TimeSpan.FromMinutes(10) + TimeSpan.FromSeconds(1));
        var after = await VerifyAsync("viewer@example.org", second);

        Assert.Equal(SignInCodeOutcome.Succeeded, inside.Outcome);
        Assert.Equal(SignInCodeOutcome.ExpiredCode, after.Outcome);
    }

    [Fact]
    public async Task Enough_wrong_codes_lock_sign_in_and_the_right_code_is_refused_until_the_lockout_ends()
    {
        await ChurchWithViewerAsync();
        var code = await RequestCodeAsync("viewer@example.org");

        var outcomes = new List<SignInCodeOutcome>();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            outcomes.Add((await VerifyAsync("viewer@example.org", Other(code))).Outcome);
        }

        Assert.Equal([.. Enumerable.Repeat(SignInCodeOutcome.WrongCode, 4), SignInCodeOutcome.TooManyAttempts], outcomes);
        Assert.Equal(SignInCodeOutcome.TooManyAttempts, (await VerifyAsync("viewer@example.org", code)).Outcome);

        // A new code cannot be had while locked out either, and after the lockout the lockout is over.
        await AsNobody().GetRequiredService<IRequestSignInCodeService>().RequestAsync("viewer@example.org");
        Assert.Single(Email.Sent);
        Clock.Advance(TimeSpan.FromMinutes(16));
        var fresh = await RequestCodeAsync("viewer@example.org");
        Assert.Equal(SignInCodeOutcome.Succeeded, (await VerifyAsync("viewer@example.org", fresh)).Outcome);
    }

    [Fact]
    public async Task A_code_issued_to_one_Login_does_not_sign_in_another()
    {
        var (church, _) = await ChurchWithViewerAsync();
        await AddLoginAsync(church, "other@example.org");
        var code = await RequestCodeAsync("viewer@example.org");

        var result = await VerifyAsync("other@example.org", code);

        Assert.NotEqual(SignInCodeOutcome.Succeeded, result.Outcome);
    }

    [Fact]
    public async Task A_Login_removed_after_its_code_was_issued_cannot_verify()
    {
        var (church, loginId) = await ChurchWithViewerAsync();
        var code = await RequestCodeAsync("viewer@example.org");
        await using (var context = church.Context())
        {
            (await context.Logins.SingleAsync(l => l.Id == loginId)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var result = await VerifyAsync("viewer@example.org", code);

        Assert.NotEqual(SignInCodeOutcome.Succeeded, result.Outcome);
    }

    [Fact]
    public async Task The_code_is_not_stored_in_plain_form()
    {
        var (church, loginId) = await ChurchWithViewerAsync();
        var code = await RequestCodeAsync("viewer@example.org");

        await using var context = church.Context();
        var stored = await context.UserTokens.Where(t => t.UserId == loginId).Select(t => t.Value).SingleAsync();

        Assert.DoesNotContain(code, stored);
    }

    [Fact]
    public async Task The_same_email_in_two_churches_is_ambiguous_and_signs_nobody_in()
    {
        var (_, _) = await ChurchWithViewerAsync("shared@example.org");
        var second = await NewChurchAsync("Second Invented Church");
        await AddLoginAsync(second, "shared@example.org");

        await AsNobody().GetRequiredService<IRequestSignInCodeService>().RequestAsync("shared@example.org");

        Assert.Empty(Email.Sent);
    }
}
