using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Abstractions.Shell;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Access;

/// <summary>Inviting, removing and changing the Role of a Login, and the session check, through their Services.</summary>
public class LoginAdministrationTests : AccessTest
{
    [Fact]
    public async Task An_Admin_invites_a_new_email_with_a_Role_and_one_invitation_is_sent()
    {
        var church = await NewChurchAsync();
        var viewerRole = await RoleIdAsync(church, "Viewer");

        var result = await AsAdmin(church).GetRequiredService<IInviteLoginService>()
            .InviteAsync(new InviteLoginRequest("new.person@example.org", viewerRole));

        Assert.Equal(InviteLoginOutcome.Invited, result.Outcome);
        await using var context = church.Context();
        var login = await context.Logins.SingleAsync(l => l.Id == result.LoginId);
        Assert.Equal(viewerRole, login.RoleId);
        Assert.Equal(church.AdminLoginId, login.InvitedByLoginId);
        Assert.NotNull(login.InvitedAt);
        Assert.Null(login.LastSignedInAt);
        var message = Assert.Single(Email.Sent);
        Assert.Equal(EmailKind.Invitation, message.Kind);
        Assert.Equal("new.person@example.org", message.To);
        Assert.Null(message.Code);
    }

    [Fact]
    public async Task Inviting_an_email_that_already_has_a_Login_is_refused_and_nothing_is_sent()
    {
        var church = await NewChurchAsync();
        await AddLoginAsync(church, "taken@example.org");

        var result = await AsAdmin(church).GetRequiredService<IInviteLoginService>()
            .InviteAsync(new InviteLoginRequest("TAKEN@example.org", await RoleIdAsync(church, "Viewer")));

        Assert.Equal(InviteLoginOutcome.EmailAlreadyHasLogin, result.Outcome);
        Assert.Empty(Email.Sent);
    }

    [Fact]
    public async Task A_removed_Login_can_be_invited_again_and_comes_back_as_itself()
    {
        var church = await NewChurchAsync();
        var first = await AddLoginAsync(church, "back@example.org");
        var admin = AsAdmin(church);
        await admin.GetRequiredService<IRemoveLoginService>().RemoveAsync(first);

        var result = await AsAdmin(church).GetRequiredService<IInviteLoginService>()
            .InviteAsync(new InviteLoginRequest("back@example.org", await RoleIdAsync(church, "Viewer")));

        Assert.Equal(InviteLoginOutcome.Invited, result.Outcome);
        Assert.Equal(first, result.LoginId);
    }

    [Theory]
    [InlineData("not an email")]
    [InlineData("name@example")]
    [InlineData("name@.example")]
    [InlineData("name@example.")]
    public async Task An_email_that_is_not_an_address_is_not_valid_and_sends_nothing(string email)
    {
        var church = await NewChurchAsync();

        var result = await AsAdmin(church).GetRequiredService<IInviteLoginService>()
            .InviteAsync(new InviteLoginRequest(email, await RoleIdAsync(church, "Viewer")));

        Assert.Equal(InviteLoginOutcome.EmailNotValid, result.Outcome);
        Assert.Empty(Email.Sent);
    }

    [Fact]
    public async Task Inviting_with_an_email_that_matches_exactly_one_Person_links_that_Person_and_none_or_several_link_nobody()
    {
        var church = await NewChurchAsync();
        await using (var context = church.Context())
        {
            var oneId = await church.AddPersonAsync("Ada", "Quillfeather");
            var twoId = await church.AddPersonAsync("Bea", "Wrenfield");
            var threeId = await church.AddPersonAsync("Cy", "Wrenfield");
            foreach (var (id, email) in new[] { (oneId, "ada@example.org"), (twoId, "twin@example.org"), (threeId, "TWIN@example.org") })
            {
                (await context.Persons.SingleAsync(p => p.Id == id)).Email = email;
            }

            await context.SaveChangesAsync();
        }

        var viewer = await RoleIdAsync(church, "Viewer");
        var invite = AsAdmin(church).GetRequiredService<IInviteLoginService>();
        var matched = await invite.InviteAsync(new InviteLoginRequest("Ada@example.org", viewer));
        var several = await invite.InviteAsync(new InviteLoginRequest("twin@example.org", viewer));
        var none = await invite.InviteAsync(new InviteLoginRequest("stranger@example.org", viewer));

        await using var check = church.Context();
        Assert.Equal("Ada", (await check.Persons.SingleAsync(p => p.Id == matched.PersonId)).FirstName);
        Assert.Null(several.PersonId);
        Assert.Null(none.PersonId);
    }

    [Fact]
    public async Task An_Admin_may_choose_the_Person_to_link_and_a_Person_of_no_such_id_is_refused()
    {
        var church = await NewChurchAsync();
        var person = await church.AddPersonAsync("Dee", "Mossgate");
        var viewer = await RoleIdAsync(church, "Viewer");
        var invite = AsAdmin(church).GetRequiredService<IInviteLoginService>();

        var chosen = await invite.InviteAsync(new InviteLoginRequest("dee@example.org", viewer, person));
        var missing = await invite.InviteAsync(new InviteLoginRequest("ghost@example.org", viewer, 999_999));

        Assert.Equal(person, chosen.PersonId);
        Assert.Equal(InviteLoginOutcome.RoleOrPersonNotFound, missing.Outcome);
    }

    [Fact]
    public async Task A_Viewer_cannot_invite_even_when_they_coordinate_a_Team()
    {
        var church = await NewChurchAsync();
        var coordinator = await church.AddPersonAsync("Eve", "Larkhill");
        await church.AddTeamAsync("Garden Team", Abstractions.Settings.TeamType.Committee, coordinator);
        var viewerLogin = await AddLoginAsync(church, "eve@example.org", personId: coordinator);

        await Assert.ThrowsAsync<NotPermittedException>(() => As(church.Id, viewerLogin).GetRequiredService<IInviteLoginService>()
            .InviteAsync(new InviteLoginRequest("someone@example.org", 1)));
        Assert.Empty(Email.Sent);
    }

    [Fact]
    public async Task Inviting_with_no_current_Login_is_refused()
    {
        var church = await NewChurchAsync();

        var viewer = await RoleIdAsync(church, "Viewer");

        await Assert.ThrowsAsync<NotPermittedException>(() => As(church.Id, null).GetRequiredService<IInviteLoginService>()
            .InviteAsync(new InviteLoginRequest("someone@example.org", viewer)));
    }

    [Fact]
    public async Task A_Login_invited_in_one_church_is_not_visible_from_another()
    {
        var first = await NewChurchAsync();
        var second = await NewChurchAsync("Second Invented Church");
        await AsAdmin(first).GetRequiredService<IInviteLoginService>()
            .InviteAsync(new InviteLoginRequest("only.here@example.org", await RoleIdAsync(first, "Viewer")));

        await using var context = second.Context();
        Assert.DoesNotContain(await context.Logins.ToListAsync(), l => l.Email == "only.here@example.org");
    }

    [Fact]
    public async Task Removing_a_Login_sets_it_aside_without_deleting_the_Person_their_Connections_or_their_Team_place()
    {
        var church = await NewChurchAsync();
        var person = await church.AddPersonAsync("Fern", "Oakbridge");
        var visitee = await church.AddPersonAsync("Gus", "Hollowell");
        var team = await church.AddTeamAsync("Visiting Team", Abstractions.Settings.TeamType.Standing, person);
        var connection = await church.AddConnectionAsync(person, team, new DateOnly(2026, 12, 1), visitee);
        var login = await AddLoginAsync(church, "fern@example.org", personId: person);

        var outcome = await AsAdmin(church).GetRequiredService<IRemoveLoginService>().RemoveAsync(login);

        Assert.Equal(RemoveLoginOutcome.Removed, outcome);
        await using var context = church.Context();
        Assert.DoesNotContain(await context.Logins.ToListAsync(), l => l.Id == login);
        Assert.True((await context.Logins.IncludingDeleted().SingleAsync(l => l.Id == login)).IsDeleted);
        Assert.Contains(await context.Persons.ToListAsync(), p => p.Id == person);
        Assert.Contains(await context.Connections.ToListAsync(), c => c.Id == connection);
        Assert.Contains(await context.TeamCaregivers.ToListAsync(), c => c.PersonId == person && c.TeamId == team);
    }

    [Fact]
    public async Task The_last_Admin_cannot_be_removed_or_demoted_but_with_two_Admins_either_can()
    {
        var church = await NewChurchAsync();
        var viewer = await RoleIdAsync(church, "Viewer");
        var admin = AsAdmin(church);

        Assert.Equal(RemoveLoginOutcome.LastAdmin, await admin.GetRequiredService<IRemoveLoginService>().RemoveAsync(church.AdminLoginId));
        Assert.Equal(ChangeLoginRoleOutcome.LastAdmin, await admin.GetRequiredService<IChangeLoginRoleService>().ChangeAsync(church.AdminLoginId, viewer));

        var adminRole = await RoleIdAsync(church, "Admin");
        var second = await AddLoginAsync(church, "second.admin@example.org", roleId: adminRole);
        Assert.Equal(ChangeLoginRoleOutcome.Changed, await AsAdmin(church).GetRequiredService<IChangeLoginRoleService>().ChangeAsync(church.AdminLoginId, viewer));
        // The demoted Admin is a Viewer now, so only the second Admin may act, and it is the last again.
        Assert.Equal(RemoveLoginOutcome.LastAdmin, await As(church.Id, second).GetRequiredService<IRemoveLoginService>().RemoveAsync(second));
    }

    [Fact]
    public async Task An_unused_Admin_invitation_is_not_another_Admin_so_the_one_signed_in_Admin_stays_the_last()
    {
        var church = await NewChurchAsync();
        var viewer = await RoleIdAsync(church, "Viewer");
        var admin = AsAdmin(church);
        var invited = (await admin.GetRequiredService<IInviteLoginService>()
            .InviteAsync(new InviteLoginRequest("pending.admin@example.org", await RoleIdAsync(church, "Admin")))).LoginId!.Value;

        Assert.Equal(RemoveLoginOutcome.LastAdmin, await admin.GetRequiredService<IRemoveLoginService>().RemoveAsync(church.AdminLoginId));
        Assert.Equal(ChangeLoginRoleOutcome.LastAdmin, await admin.GetRequiredService<IChangeLoginRoleService>().ChangeAsync(church.AdminLoginId, viewer));
        var logins = (await admin.GetRequiredService<IGetLoginsAndRolesService>().GetAsync()).Logins;
        Assert.True(logins.Single(l => l.LoginId == church.AdminLoginId).IsOnlyAdmin);
        Assert.False(logins.Single(l => l.LoginId == invited).IsOnlyAdmin);

        // Once the invitation is used it is another Admin, and the first may go.
        await using (var context = church.Context())
        {
            (await context.Logins.SingleAsync(l => l.Id == invited)).LastSignedInAt = Clock.GetUtcNow();
            await context.SaveChangesAsync();
        }

        Assert.Equal(ChangeLoginRoleOutcome.Changed, await admin.GetRequiredService<IChangeLoginRoleService>().ChangeAsync(church.AdminLoginId, viewer));
    }

    [Fact]
    public async Task Removing_and_changing_need_the_permission_to_change_Settings()
    {
        var church = await NewChurchAsync();
        var viewerLogin = await AddLoginAsync(church, "viewer@example.org");
        var viewer = As(church.Id, viewerLogin);

        await Assert.ThrowsAsync<NotPermittedException>(() => viewer.GetRequiredService<IRemoveLoginService>().RemoveAsync(church.AdminLoginId));
        await Assert.ThrowsAsync<NotPermittedException>(() => viewer.GetRequiredService<IChangeLoginRoleService>().ChangeAsync(viewerLogin, 1));
    }

    [Fact]
    public async Task A_removed_Logins_existing_session_is_rejected_at_the_next_validation()
    {
        var church = await NewChurchAsync();
        var login = await AddLoginAsync(church, "session@example.org");
        await using (var context = church.Context())
        {
            (await context.Logins.SingleAsync(l => l.Id == login)).SecurityStamp = "stamp-one";
            await context.SaveChangesAsync();
        }

        var validator = AsNobody().GetRequiredService<IValidateLoginSessionProcessor>();
        Assert.True(await validator.IsValidAsync(church.Id, login, "stamp-one"));
        Assert.False(await validator.IsValidAsync(church.Id, login, "another-stamp"));

        await AsAdmin(church).GetRequiredService<IRemoveLoginService>().RemoveAsync(login);

        Assert.False(await validator.IsValidAsync(church.Id, login, "stamp-one"));
        var removed = await AsAdmin(church).GetRequiredService<IGetCurrentUserService>().GetAsync();
        Assert.Equal(church.AdminLoginId, removed.LoginId);
        await Assert.ThrowsAsync<NotPermittedException>(() => As(church.Id, login).GetRequiredService<IGetCurrentUserService>().GetAsync());
    }

    [Fact]
    public async Task A_Role_change_is_reflected_in_what_the_current_user_Service_returns()
    {
        var church = await NewChurchAsync();
        var login = await AddLoginAsync(church, "changing@example.org");
        var adminRole = await RoleIdAsync(church, "Admin");
        var asLogin = As(church.Id, login);
        Assert.False((await asLogin.GetRequiredService<IGetCurrentUserService>().GetAsync()).IsAdmin);

        await AsAdmin(church).GetRequiredService<IChangeLoginRoleService>().ChangeAsync(login, adminRole);

        var user = await As(church.Id, login).GetRequiredService<IGetCurrentUserService>().GetAsync();
        Assert.True(user.IsAdmin);
        Assert.True(user.CanSeeSettings);
    }

    [Fact]
    public async Task The_first_Admin_step_creates_one_Admin_when_the_church_has_no_Login_and_nothing_when_run_again()
    {
        var churchId = await new CreateChurchWithDefaultsProcessor(Database.Options, Clock).CreateAsync("Brand New Church", new DateOnly(2026, 12, 20));
        var step = AsNobody().GetRequiredService<ICreateFirstAdminProcessor>();

        var first = await step.CreateAsync(churchId, "first.admin@example.org");
        var again = await step.CreateAsync(churchId, "first.admin@example.org");

        Assert.Equal(FirstAdminOutcome.Created, first);
        Assert.Equal(FirstAdminOutcome.AlreadyHasLogin, again);
        await using var context = Context(churchId);
        var login = await context.Logins.Include(l => l.Role).SingleAsync();
        Assert.Equal("first.admin@example.org", login.Email);
        Assert.Equal(BuiltInRole.Admin, login.Role!.BuiltIn);
    }

    [Fact]
    public async Task The_first_Admin_step_with_no_email_creates_nothing_and_says_so()
    {
        var churchId = await new CreateChurchWithDefaultsProcessor(Database.Options, Clock).CreateAsync("Brand New Church", new DateOnly(2026, 12, 20));

        var outcome = await AsNobody().GetRequiredService<ICreateFirstAdminProcessor>().CreateAsync(churchId, "  ");

        Assert.Equal(FirstAdminOutcome.NoEmailConfigured, outcome);
        await using var context = Context(churchId);
        Assert.Empty(await context.Logins.ToListAsync());
    }

    [Fact]
    public async Task The_first_Admin_can_then_sign_in_with_a_code()
    {
        var churchId = await new CreateChurchWithDefaultsProcessor(Database.Options, Clock).CreateAsync("Brand New Church", new DateOnly(2026, 12, 20));
        await AsNobody().GetRequiredService<ICreateFirstAdminProcessor>().CreateAsync(churchId, "first.admin@example.org");

        await AsNobody().GetRequiredService<IRequestSignInCodeService>().RequestAsync("first.admin@example.org");
        var result = await AsNobody().GetRequiredService<IVerifySignInCodeService>().VerifyAsync("first.admin@example.org", Email.Sent.Single().Code!);

        Assert.Equal(SignInCodeOutcome.Succeeded, result.Outcome);
    }
}
