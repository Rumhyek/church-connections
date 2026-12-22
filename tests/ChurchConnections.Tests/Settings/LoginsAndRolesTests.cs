using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Access;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>The Logins and Roles section: its read, linking a Login to a Person, and adding and removing a Role, through the Services.</summary>
public class LoginsAndRolesTests : AccessTest
{
    private static Task<LoginsAndRoles> ReadAsync(IServiceProvider scope) => scope.GetRequiredService<IGetLoginsAndRolesService>().GetAsync();

    // ---- The read ----

    [Fact]
    public async Task A_new_church_has_exactly_the_Roles_Admin_and_Viewer_with_their_permissions_in_words()
    {
        var church = await NewChurchAsync();

        var section = await ReadAsync(AsAdmin(church));

        Assert.Equal(["Admin", "Viewer"], section.Roles.Select(r => r.Name));
        Assert.All(section.Roles, r => Assert.False(r.IsCustom));
        var admin = section.Roles.Single(r => r.Name == "Admin");
        var viewer = section.Roles.Single(r => r.Name == "Viewer");
        Assert.Equal([Permission.SeeCareLists, Permission.SeeTimelines, Permission.SeeInsights, Permission.ChangeSettings], admin.Permissions);
        Assert.Equal([Permission.SeeCareLists, Permission.SeeTimelines], viewer.Permissions);
        Assert.Equal("See Care lists and see Timelines.", viewer.Sentence);
        Assert.Equal("See Care lists, see Timelines, see Insights and change Settings.", admin.Sentence);
        Assert.False(admin.CanRemove);
        Assert.False(viewer.CanRemove);
    }

    [Fact]
    public async Task A_custom_Role_may_be_given_See_Care_lists_See_Timelines_and_See_Insights_and_nothing_else()
    {
        var church = await NewChurchAsync();

        var section = await ReadAsync(AsAdmin(church));

        Assert.Equal([Permission.SeeCareLists, Permission.SeeTimelines, Permission.SeeInsights], section.GrantablePermissions);
    }

    [Fact]
    public async Task The_Login_made_for_the_first_Admin_reads_as_an_Admin_and_the_only_Admin()
    {
        var churchId = await new CreateChurchWithDefaultsProcessor(Database.Options, Clock).CreateAsync("Brand New Church", new DateOnly(2026, 12, 20));
        await AsNobody().GetRequiredService<ICreateFirstAdminProcessor>().CreateAsync(churchId, "first.admin@example.org");
        int loginId;
        await using (var context = Context(churchId))
        {
            loginId = await context.Logins.Select(l => l.Id).SingleAsync();
            // The first Admin signs in with a code before they can read this page.
            (await context.Logins.SingleAsync(l => l.Id == loginId)).LastSignedInAt = Clock.GetUtcNow();
            await context.SaveChangesAsync();
        }

        var section = await ReadAsync(As(churchId, loginId));

        var row = Assert.Single(section.Logins);
        Assert.Equal("first.admin@example.org", row.Email);
        Assert.Equal("Admin", row.RoleName);
        Assert.True(row.IsOnlyAdmin);
    }

    [Fact]
    public async Task Each_Login_shows_its_Person_Role_last_sign_in_and_whether_it_is_an_unused_invitation()
    {
        var church = await NewChurchAsync();
        var person = await church.AddPersonAsync("Hazel", "Tarnwick");
        var used = await AddLoginAsync(church, "hazel@example.org", personId: person);
        await using (var context = church.Context())
        {
            (await context.Logins.SingleAsync(l => l.Id == used)).LastSignedInAt = new DateTimeOffset(2026, 12, 14, 9, 30, 0, TimeSpan.Zero);
            await context.SaveChangesAsync();
        }

        var invited = (await AsAdmin(church).GetRequiredService<IInviteLoginService>()
            .InviteAsync(new InviteLoginRequest("pending@example.org", await RoleIdAsync(church, "Viewer")))).LoginId;

        var section = await ReadAsync(AsAdmin(church));

        var usedRow = section.Logins.Single(l => l.LoginId == used);
        Assert.Equal("Hazel Tarnwick", usedRow.PersonName);
        Assert.Equal(person, usedRow.PersonId);
        Assert.Equal(new DateOnly(2026, 12, 14), usedRow.LastSignedInOn);
        Assert.False(usedRow.IsInvitation);
        Assert.False(usedRow.IsOnlyAdmin);
        var invitedRow = section.Logins.Single(l => l.LoginId == invited);
        Assert.True(invitedRow.IsInvitation);
        Assert.Null(invitedRow.PersonName);
        Assert.Null(invitedRow.LastSignedInOn);
        Assert.Equal("Viewer", invitedRow.RoleName);
    }

    [Fact]
    public async Task The_number_of_Logins_holding_each_Role_is_right_and_a_removed_Login_is_not_counted()
    {
        var church = await NewChurchAsync();
        var elders = await AddCustomRoleAsync(church, "Elders", Permission.SeeCareLists, Permission.SeeInsights);
        await AddLoginAsync(church, "one@example.org");
        await AddLoginAsync(church, "two@example.org");
        var gone = await AddLoginAsync(church, "three@example.org", roleId: elders);
        await AddLoginAsync(church, "four@example.org", roleId: elders);
        await AsAdmin(church).GetRequiredService<IRemoveLoginService>().RemoveAsync(gone);

        var roles = (await ReadAsync(AsAdmin(church))).Roles;

        Assert.Equal(1, roles.Single(r => r.Name == "Admin").LoginCount);
        Assert.Equal(2, roles.Single(r => r.Name == "Viewer").LoginCount);
        var custom = roles.Single(r => r.Name == "Elders");
        Assert.Equal(1, custom.LoginCount);
        Assert.True(custom.IsCustom);
        Assert.False(custom.CanRemove);
        Assert.Equal("See Care lists and see Insights.", custom.Sentence);
    }

    [Fact]
    public async Task Only_the_Admin_who_is_alone_is_marked_the_only_Admin()
    {
        var church = await NewChurchAsync();
        Assert.True((await ReadAsync(AsAdmin(church))).Logins.Single(l => l.LoginId == church.AdminLoginId).IsOnlyAdmin);

        var second = await AddLoginAsync(church, "second@example.org", "Admin");

        var logins = (await ReadAsync(AsAdmin(church))).Logins;
        Assert.All(logins, l => Assert.False(l.IsOnlyAdmin));
        Assert.Contains(logins, l => l.LoginId == second);
    }

    [Fact]
    public async Task Another_churchs_Logins_and_Roles_never_appear()
    {
        var first = await NewChurchAsync();
        var second = await NewChurchAsync("Second Invented Church");
        await AddCustomRoleAsync(second, "Elders", Permission.SeeCareLists);
        await AddLoginAsync(second, "elsewhere@example.org");

        var section = await ReadAsync(AsAdmin(first));

        Assert.DoesNotContain(section.Logins, l => l.Email == "elsewhere@example.org");
        Assert.DoesNotContain(section.Roles, r => r.Name == "Elders");
    }

    [Fact]
    public async Task Reading_the_section_is_refused_to_a_Viewer()
    {
        var church = await NewChurchAsync();
        var viewer = await AddLoginAsync(church, "viewer@example.org");

        await Assert.ThrowsAsync<NotPermittedException>(() => ReadAsync(As(church.Id, viewer)));
    }

    // ---- Logins: the rules around Roles and removal that need the section's read ----

    [Fact]
    public async Task An_invitation_appears_at_once_as_an_unused_invitation_with_the_chosen_custom_Role()
    {
        var church = await NewChurchAsync();
        var elders = await AddCustomRoleAsync(church, "Elders", Permission.SeeCareLists, Permission.SeeInsights);

        await AsAdmin(church).GetRequiredService<IInviteLoginService>().InviteAsync(new InviteLoginRequest("elder@example.org", elders));

        var row = Assert.Single((await ReadAsync(AsAdmin(church))).Logins, l => l.Email == "elder@example.org");
        Assert.True(row.IsInvitation);
        Assert.Equal("Elders", row.RoleName);
    }

    [Fact]
    public async Task A_Role_change_shows_in_the_next_read_and_with_two_Admins_the_other_reads_as_the_only_Admin()
    {
        var church = await NewChurchAsync();
        var second = await AddLoginAsync(church, "second@example.org", "Admin");
        var viewer = await RoleIdAsync(church, "Viewer");

        await AsAdmin(church).GetRequiredService<IChangeLoginRoleService>().ChangeAsync(church.AdminLoginId, viewer);

        var logins = (await ReadAsync(As(church.Id, second))).Logins;
        Assert.Equal("Viewer", logins.Single(l => l.LoginId == church.AdminLoginId).RoleName);
        Assert.True(logins.Single(l => l.LoginId == second).IsOnlyAdmin);
    }

    [Fact]
    public async Task Two_Admins_demoting_each_other_at_the_same_moment_leave_one_Admin()
    {
        for (var round = 0; round < 5; round++)
        {
            var church = await NewChurchAsync($"Race Church {round}");
            var second = await AddLoginAsync(church, "second@example.org", "Admin");
            var viewer = await RoleIdAsync(church, "Viewer");
            var firstScope = As(church.Id, church.AdminLoginId);
            var secondScope = As(church.Id, second);

            var outcomes = await Task.WhenAll(
                Settle(() => firstScope.GetRequiredService<IChangeLoginRoleService>().ChangeAsync(second, viewer)),
                Settle(() => secondScope.GetRequiredService<IChangeLoginRoleService>().ChangeAsync(church.AdminLoginId, viewer)));

            await using var context = church.Context();
            Assert.Equal(1, await context.Logins.CountAsync(l => l.Role!.BuiltIn == BuiltInRole.Admin));
            Assert.Contains(outcomes, o => o == "Changed");
        }
    }

    [Fact]
    public async Task Two_Admins_removing_each_other_at_the_same_moment_leave_one_Admin()
    {
        for (var round = 0; round < 5; round++)
        {
            var church = await NewChurchAsync($"Removal Race Church {round}");
            var second = await AddLoginAsync(church, "second@example.org", "Admin");
            var firstScope = As(church.Id, church.AdminLoginId);
            var secondScope = As(church.Id, second);

            await Task.WhenAll(
                Settle(() => firstScope.GetRequiredService<IRemoveLoginService>().RemoveAsync(second)),
                Settle(() => secondScope.GetRequiredService<IRemoveLoginService>().RemoveAsync(church.AdminLoginId)));

            await using var context = church.Context();
            Assert.Equal(1, await context.Logins.CountAsync(l => l.Role!.BuiltIn == BuiltInRole.Admin));
        }
    }

    private static async Task<string> Settle<T>(Func<Task<T>> action)
    {
        try
        {
            return (await action())!.ToString()!;
        }
        catch (NotPermittedException)
        {
            // The other Admin won the race and this one is no longer an Admin.
            return "NotPermitted";
        }
    }

    [Fact]
    public async Task Removing_a_Login_keeps_the_audit_history_of_who_logged_the_Connection()
    {
        var church = await NewChurchAsync();
        var person = await church.AddPersonAsync("Ivy", "Brackenholt");
        var visitee = await church.AddPersonAsync("Jon", "Fernsby");
        var team = await church.AddTeamAsync("Visiting Team", TeamType.Standing, person);
        var login = await AddLoginAsync(church, "ivy@example.org", personId: person);
        await using (var context = church.Context())
        {
            var connection = await church.AddConnectionAsync(person, team, new DateOnly(2026, 12, 1), visitee);
            (await context.Connections.SingleAsync(c => c.Id == connection)).LoggedByLoginId = login;
            await context.SaveChangesAsync();
        }

        await AsAdmin(church).GetRequiredService<IRemoveLoginService>().RemoveAsync(login);

        await using var check = church.Context();
        var loggedBy = await check.Connections.Select(c => c.LoggedByLoginId).SingleAsync();
        Assert.Equal(login, loggedBy);
        Assert.Equal("ivy@example.org", (await check.Logins.IncludingDeleted().SingleAsync(l => l.Id == loggedBy)).Email);
        Assert.Contains(await check.TeamCaregivers.ToListAsync(), c => c.PersonId == person);
    }

    [Fact]
    public async Task Changing_the_Role_of_or_removing_the_Login_of_a_Teams_Coordinator_leaves_the_Coordinator_as_it_was()
    {
        var church = await NewChurchAsync();
        var coordinator = await church.AddPersonAsync("Kit", "Lowmarsh");
        var team = await church.AddTeamAsync("Garden Team", TeamType.Committee, coordinator);
        await using (var context = church.Context())
        {
            (await context.Teams.SingleAsync(t => t.Id == team)).CoordinatorId = coordinator;
            await context.SaveChangesAsync();
        }

        var login = await AddLoginAsync(church, "kit@example.org", personId: coordinator);
        var admin = AsAdmin(church);
        await admin.GetRequiredService<IChangeLoginRoleService>().ChangeAsync(login, await RoleIdAsync(church, "Admin"));
        await admin.GetRequiredService<IRemoveLoginService>().RemoveAsync(login);

        await using var check = church.Context();
        Assert.Equal(coordinator, (await check.Teams.SingleAsync(t => t.Id == team)).CoordinatorId);
    }

    // ---- Linking a Login to a Person ----

    [Fact]
    public async Task A_Login_is_linked_changed_and_cleared()
    {
        var church = await NewChurchAsync();
        var first = await church.AddPersonAsync("Lena", "Ashcombe");
        var second = await church.AddPersonAsync("Milo", "Ashcombe");
        var login = await AddLoginAsync(church, "someone@example.org");
        var link = AsAdmin(church).GetRequiredService<ILinkLoginToPersonService>();

        Assert.Equal(LinkLoginToPersonOutcome.Linked, await link.LinkAsync(login, first));
        Assert.Equal(first, (await ReadAsync(AsAdmin(church))).Logins.Single(l => l.LoginId == login).PersonId);

        Assert.Equal(LinkLoginToPersonOutcome.Linked, await link.LinkAsync(login, second));
        Assert.Equal("Milo Ashcombe", (await ReadAsync(AsAdmin(church))).Logins.Single(l => l.LoginId == login).PersonName);

        Assert.Equal(LinkLoginToPersonOutcome.Cleared, await link.LinkAsync(login, null));
        Assert.Null((await ReadAsync(AsAdmin(church))).Logins.Single(l => l.LoginId == login).PersonId);
    }

    [Fact]
    public async Task A_Person_already_linked_to_another_Login_is_refused_and_a_Login_may_stay_linked_to_the_same_Person()
    {
        var church = await NewChurchAsync();
        var person = await church.AddPersonAsync("Nell", "Pearcroft");
        var holder = await AddLoginAsync(church, "holder@example.org", personId: person);
        var other = await AddLoginAsync(church, "other@example.org");
        var link = AsAdmin(church).GetRequiredService<ILinkLoginToPersonService>();

        Assert.Equal(LinkLoginToPersonOutcome.PersonAlreadyLinked, await link.LinkAsync(other, person));
        Assert.Equal(LinkLoginToPersonOutcome.Linked, await link.LinkAsync(holder, person));
        Assert.Null((await ReadAsync(AsAdmin(church))).Logins.Single(l => l.LoginId == other).PersonId);
    }

    [Fact]
    public async Task A_Person_whose_Login_was_removed_may_be_linked_to_another_Login()
    {
        var church = await NewChurchAsync();
        var person = await church.AddPersonAsync("Odo", "Quennell");
        var old = await AddLoginAsync(church, "old@example.org", personId: person);
        var fresh = await AddLoginAsync(church, "fresh@example.org");
        await AsAdmin(church).GetRequiredService<IRemoveLoginService>().RemoveAsync(old);

        Assert.Equal(LinkLoginToPersonOutcome.Linked, await AsAdmin(church).GetRequiredService<ILinkLoginToPersonService>().LinkAsync(fresh, person));
    }

    [Fact]
    public async Task Linking_a_Login_or_Person_that_does_not_exist_or_belongs_to_another_church_is_not_found()
    {
        var church = await NewChurchAsync();
        var other = await NewChurchAsync("Second Invented Church");
        var strangerPerson = await other.AddPersonAsync("Pru", "Rushmere");
        var login = await AddLoginAsync(church, "someone@example.org");
        var link = AsAdmin(church).GetRequiredService<ILinkLoginToPersonService>();

        Assert.Equal(LinkLoginToPersonOutcome.NotFound, await link.LinkAsync(login, strangerPerson));
        Assert.Equal(LinkLoginToPersonOutcome.NotFound, await link.LinkAsync(999_999, null));
    }

    [Fact]
    public async Task Linking_is_refused_to_a_Viewer()
    {
        var church = await NewChurchAsync();
        var viewer = await AddLoginAsync(church, "viewer@example.org");

        await Assert.ThrowsAsync<NotPermittedException>(() => As(church.Id, viewer).GetRequiredService<ILinkLoginToPersonService>().LinkAsync(viewer, null));
        await Assert.ThrowsAsync<NotPermittedException>(() => As(church.Id, viewer).GetRequiredService<IFindPersonToLinkService>().FindAsync("a"));
    }

    [Fact]
    public async Task Finding_a_Person_to_link_searches_by_name_and_says_who_already_has_a_Login()
    {
        var church = await NewChurchAsync();
        var household = await church.AddHouseholdAsync("Thistlewood");
        var taken = await church.AddPersonAsync("Pia", "Thistlewood", household);
        await church.AddPersonAsync("Quin", "Thistlewood", household);
        await church.AddPersonAsync("Rae", "Unrelated");
        await AddLoginAsync(church, "pia@example.org", personId: taken);

        var found = await AsAdmin(church).GetRequiredService<IFindPersonToLinkService>().FindAsync("thistle");

        Assert.Equal(["Pia Thistlewood", "Quin Thistlewood"], found.Select(p => p.Name));
        Assert.Equal([true, false], found.Select(p => p.IsLinkedToAnotherLogin));
        Assert.All(found, p => Assert.Equal("Thistlewood", p.HouseholdName));
        Assert.Empty(await AsAdmin(church).GetRequiredService<IFindPersonToLinkService>().FindAsync("   "));
    }

    // ---- Roles ----

    [Fact]
    public async Task A_new_custom_Role_appears_with_its_permissions_and_a_count_of_zero()
    {
        var church = await NewChurchAsync();

        var result = await AsAdmin(church).GetRequiredService<IAddRoleService>()
            .AddAsync("  Elders ", [Permission.SeeInsights, Permission.SeeCareLists]);

        Assert.Equal(AddRoleOutcome.Added, result.Outcome);
        var role = Assert.Single((await ReadAsync(AsAdmin(church))).Roles, r => r.RoleId == result.RoleId);
        Assert.Equal("Elders", role.Name);
        Assert.True(role.IsCustom);
        Assert.Equal([Permission.SeeCareLists, Permission.SeeInsights], role.Permissions);
        Assert.Equal(0, role.LoginCount);
        Assert.True(role.CanRemove);
    }

    [Fact]
    public async Task A_new_custom_Role_can_be_chosen_when_inviting_and_sees_no_optional_field_until_Privacy_says_so()
    {
        var church = await NewChurchAsync();
        var added = await AsAdmin(church).GetRequiredService<IAddRoleService>().AddAsync("Elders", [Permission.SeeCareLists]);

        var invited = await AsAdmin(church).GetRequiredService<IInviteLoginService>().InviteAsync(new InviteLoginRequest("elder@example.org", added.RoleId!.Value));

        Assert.Equal(InviteLoginOutcome.Invited, invited.Outcome);
        await using var context = church.Context();
        Assert.Empty(await context.FieldPrivacyRoles.Where(r => r.RoleId == added.RoleId).ToListAsync());
    }

    [Theory]
    [InlineData("", AddRoleOutcome.NameEmpty)]
    [InlineData("   ", AddRoleOutcome.NameEmpty)]
    [InlineData("elders", AddRoleOutcome.NameInUse)]
    [InlineData("ADMIN", AddRoleOutcome.NameInUse)]
    [InlineData("viewer", AddRoleOutcome.NameInUse)]
    public async Task A_Role_is_refused_for_an_empty_name_or_one_already_in_use_in_any_letter_case(string name, AddRoleOutcome expected)
    {
        var church = await NewChurchAsync();
        await AddCustomRoleAsync(church, "Elders", Permission.SeeCareLists);

        var result = await AsAdmin(church).GetRequiredService<IAddRoleService>().AddAsync(name, [Permission.SeeCareLists]);

        Assert.Equal(expected, result.Outcome);
        Assert.Null(result.RoleId);
        Assert.Equal(3, (await ReadAsync(AsAdmin(church))).Roles.Count);
    }

    [Fact]
    public async Task A_Role_with_nothing_ticked_or_with_Change_Settings_is_refused()
    {
        var church = await NewChurchAsync();
        var add = AsAdmin(church).GetRequiredService<IAddRoleService>();

        Assert.Equal(AddRoleOutcome.NoPermissions, (await add.AddAsync("Empty", [])).Outcome);
        Assert.Equal(AddRoleOutcome.PermissionNotGrantable, (await add.AddAsync("Sneaky", [Permission.SeeCareLists, Permission.ChangeSettings])).Outcome);
        Assert.Equal(2, (await ReadAsync(AsAdmin(church))).Roles.Count);
    }

    [Fact]
    public async Task A_Role_may_take_the_name_of_one_that_was_removed()
    {
        var church = await NewChurchAsync();
        var first = await AsAdmin(church).GetRequiredService<IAddRoleService>().AddAsync("Elders", [Permission.SeeCareLists]);
        await AsAdmin(church).GetRequiredService<IRemoveRoleService>().RemoveAsync(first.RoleId!.Value);

        var again = await AsAdmin(church).GetRequiredService<IAddRoleService>().AddAsync("elders", [Permission.SeeTimelines]);

        Assert.Equal(AddRoleOutcome.Added, again.Outcome);
    }

    [Fact]
    public async Task Inviting_changing_a_Role_and_removing_a_Login_are_refused_to_a_Viewer_a_custom_Role_and_a_Teams_Coordinator()
    {
        var church = await NewChurchAsync();
        var viewer = await AddLoginAsync(church, "viewer.logins@example.org");
        var customRole = await AddCustomRoleAsync(church, "Everything but Settings", Permission.SeeCareLists, Permission.SeeTimelines, Permission.SeeInsights);
        var custom = await AddLoginAsync(church, "custom.logins@example.org", roleId: customRole);
        var coordinator = await church.AddPersonAsync("Cory", "Coordinator");
        await church.AddTeamAsync("Coordinated Team", TeamType.Committee, coordinator);
        var coordinating = await AddLoginAsync(church, "coordinator.logins@example.org", personId: coordinator);
        var viewerRole = await RoleIdAsync(church, "Viewer");

        foreach (var login in new[] { viewer, custom, coordinating })
        {
            var scope = As(church.Id, login);
            await Assert.ThrowsAsync<NotPermittedException>(() => scope.GetRequiredService<IInviteLoginService>().InviteAsync(new InviteLoginRequest("someone@example.org", viewerRole)));
            await Assert.ThrowsAsync<NotPermittedException>(() => scope.GetRequiredService<IChangeLoginRoleService>().ChangeAsync(viewer, customRole));
            await Assert.ThrowsAsync<NotPermittedException>(() => scope.GetRequiredService<IRemoveLoginService>().RemoveAsync(viewer));
        }

        var read = await ReadAsync(AsAdmin(church));
        Assert.DoesNotContain(read.Logins, l => l.Email == "someone@example.org");
        Assert.Equal(viewerRole, read.Logins.Single(l => l.LoginId == viewer).RoleId);
    }

    [Fact]
    public async Task Adding_a_Role_is_refused_to_a_Viewer()
    {
        var church = await NewChurchAsync();
        var viewer = await AddLoginAsync(church, "viewer@example.org");

        await Assert.ThrowsAsync<NotPermittedException>(() => As(church.Id, viewer).GetRequiredService<IAddRoleService>().AddAsync("Elders", [Permission.SeeCareLists]));
    }

    [Fact]
    public async Task An_unused_custom_Role_is_removed_and_its_field_visibility_settings_go_with_it()
    {
        var church = await NewChurchAsync();
        var roleId = (await AsAdmin(church).GetRequiredService<IAddRoleService>().AddAsync("Elders", [Permission.SeeCareLists])).RoleId!.Value;
        await using (var context = church.Context())
        {
            var privacy = await context.FieldPrivacies.Include(p => p.Roles).FirstAsync();
            privacy.Roles.Add(new FieldPrivacyRole { RoleId = roleId });
            await context.SaveChangesAsync();
        }

        var outcome = await AsAdmin(church).GetRequiredService<IRemoveRoleService>().RemoveAsync(roleId);

        Assert.Equal(RemoveRoleOutcome.Removed, outcome);
        Assert.DoesNotContain((await ReadAsync(AsAdmin(church))).Roles, r => r.RoleId == roleId);
        await using var check = church.Context();
        Assert.Empty(await check.FieldPrivacyRoles.Where(r => r.RoleId == roleId).ToListAsync());
        Assert.NotEmpty(await check.FieldPrivacyRoles.ToListAsync());
    }

    [Fact]
    public async Task A_Role_a_Login_holds_and_a_built_in_Role_are_refused()
    {
        var church = await NewChurchAsync();
        var elders = await AddCustomRoleAsync(church, "Elders", Permission.SeeCareLists);
        await AddLoginAsync(church, "elder@example.org", roleId: elders);
        var remove = AsAdmin(church).GetRequiredService<IRemoveRoleService>();

        Assert.Equal(RemoveRoleOutcome.InUse, await remove.RemoveAsync(elders));
        Assert.Equal(RemoveRoleOutcome.BuiltIn, await remove.RemoveAsync(await RoleIdAsync(church, "Viewer")));
        Assert.Equal(RemoveRoleOutcome.BuiltIn, await remove.RemoveAsync(await RoleIdAsync(church, "Admin")));
        Assert.Equal(RemoveRoleOutcome.NotFound, await remove.RemoveAsync(999_999));
        Assert.Equal(3, (await ReadAsync(AsAdmin(church))).Roles.Count);
    }

    [Fact]
    public async Task Removing_a_Role_and_giving_the_Role_to_someone_wait_for_each_other_so_a_Login_never_holds_a_removed_Role()
    {
        var church = await NewChurchAsync();
        var elders = await AddCustomRoleAsync(church, "Elders", Permission.SeeCareLists);

        // Another Admin is part-way through an invitation or Role change: it holds the church's Login lock.
        await using var holder = Context(church.Id, church.AdminLoginId);
        await using var held = await holder.Database.BeginTransactionAsync();
        await holder.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({1805}, {church.Id})");

        var removal = AsAdmin(church).GetRequiredService<IRemoveRoleService>().RemoveAsync(elders);
        var invitation = AsAdmin(church).GetRequiredService<IInviteLoginService>().InviteAsync(new InviteLoginRequest("elder@example.org", elders));
        await Task.Delay(TimeSpan.FromSeconds(1));
        Assert.False(removal.IsCompleted);
        Assert.False(invitation.IsCompleted);

        await held.CommitAsync();
        var outcomes = (await removal, (await invitation).Outcome);

        // Whichever went first, the other saw it: a Role in use is not removed and a removed Role is not given.
        Assert.True(
            outcomes is (RemoveRoleOutcome.InUse, InviteLoginOutcome.Invited) or (RemoveRoleOutcome.Removed, InviteLoginOutcome.RoleOrPersonNotFound),
            outcomes.ToString());
    }

    [Fact]
    public async Task Removing_a_Role_is_refused_to_a_Viewer()
    {
        var church = await NewChurchAsync();
        var viewer = await AddLoginAsync(church, "viewer@example.org");

        await Assert.ThrowsAsync<NotPermittedException>(() => As(church.Id, viewer).GetRequiredService<IRemoveRoleService>().RemoveAsync(1));
    }

    // ---- The line in the Settings list ----

    [Fact]
    public async Task The_Settings_list_says_how_many_Logins_and_Roles_there_are()
    {
        var church = await NewChurchAsync();
        await AddLoginAsync(church, "one@example.org");
        await AddCustomRoleAsync(church, "Elders", Permission.SeeCareLists);

        var summaries = await AsAdmin(church).GetRequiredService<IGetSettingsSummaryService>().GetAsync();

        var line = summaries.Single(s => s.Section == SettingsSection.LoginsAndRoles);
        Assert.Equal("2 Logins, 3 Roles", line.Text);
        Assert.False(line.IsWarning);
    }

    [Fact]
    public async Task The_Settings_line_uses_the_singular_for_one_Login()
    {
        var church = await NewChurchAsync();

        var summaries = await AsAdmin(church).GetRequiredService<IGetSettingsSummaryService>().GetAsync();

        Assert.Equal("1 Login, 2 Roles", summaries.Single(s => s.Section == SettingsSection.LoginsAndRoles).Text);
    }
}
