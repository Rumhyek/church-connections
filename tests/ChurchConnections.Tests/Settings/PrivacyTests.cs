using ChurchConnections.Abstractions.Person;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>The Privacy section's Services, and what the Services that read fields then do with what was saved.</summary>
public class PrivacyTests : SettingsSectionsTest
{
    private static Task<PrivacySettings> PrivacyAsync(IServiceProvider scope) => scope.GetRequiredService<IGetPrivacySettingsService>().GetAsync();

    private static PrivacyField Row(PrivacySettings settings, BuiltInField field) => settings.Fields.Single(f => f.BuiltIn == field);

    private static PrivacySettingsDraft DraftOf(PrivacySettings settings) => new(settings.NotesEnabled, settings.Fields);

    private static PrivacySettingsDraft With(PrivacySettings settings, BuiltInField field, Func<PrivacyField, PrivacyField> change) =>
        new(settings.NotesEnabled, settings.Fields.Select(f => f.BuiltIn == field ? change(f) : f).ToList());

    private static Task<SaveSettingsResult> SaveAsync(IServiceProvider scope, PrivacySettingsDraft draft) =>
        scope.GetRequiredService<ISavePrivacySettingsService>().SaveAsync(draft);

    [Fact]
    public async Task A_new_church_returns_the_starting_settings_with_Admin_and_Viewer_columns_and_no_Coordinator_column_among_the_Roles()
    {
        var church = await NewChurchAsync();
        var customRole = await AddCustomRoleAsync(church, "Elder", Permission.SeeCareLists);
        var admin = await RoleIdAsync(church, "Admin");
        var viewer = await RoleIdAsync(church, "Viewer");

        var settings = await PrivacyAsync(CallAsAdmin(church));

        Assert.False(settings.NotesEnabled);
        Assert.Equal(["Admin", "Viewer", "Elder"], settings.Roles.Select(r => r.Name).ToArray());
        Assert.Equal([true, false, false], settings.Roles.Select(r => r.IsAdmin).ToArray());
        Assert.Equal(
            [BuiltInField.Note, BuiltInField.Mood, BuiltInField.Reason, BuiltInField.Circumstance, BuiltInField.SensitiveItems],
            settings.Fields.Select(f => f.BuiltIn!.Value).ToArray());
        Assert.All(settings.Fields, f => Assert.Equal([admin], f.RoleIds.ToArray()));
        Assert.Equal(
            [false, true, true, true, true],
            settings.Fields.Select(f => f.TeamCoordinatorSees).ToArray());
        Assert.Equal([false, false, true, true, false], settings.Fields.Select(f => f.MayPrint).ToArray());
        Assert.DoesNotContain(viewer, settings.Fields.SelectMany(f => f.RoleIds));
        Assert.DoesNotContain(customRole, settings.Fields.SelectMany(f => f.RoleIds));
    }

    [Fact]
    public async Task A_Custom_field_is_a_row_with_nothing_ticked_until_the_Admin_saves_it()
    {
        var church = await NewChurchAsync();
        int definitionId;
        await using (var context = church.Context())
        {
            var definition = new CustomFieldDefinition { Name = "Allergies", DataType = CustomFieldDataType.Text };
            context.CustomFieldDefinitions.Add(definition);
            await context.SaveChangesAsync();
            definitionId = definition.Id;
        }

        var admin = CallAsAdmin(church);
        var before = (await PrivacyAsync(admin)).Fields.Single(f => f.CustomFieldDefinitionId == definitionId);
        var viewer = await RoleIdAsync(church, "Viewer");
        var settings = await PrivacyAsync(admin);
        var result = await SaveAsync(admin, new PrivacySettingsDraft(false,
            settings.Fields.Select(f => f.CustomFieldDefinitionId == definitionId ? f with { RoleIds = [viewer], MayPrint = true } : f).ToList()));

        Assert.Equal(("Allergies", false, false), (before.Name, before.TeamCoordinatorSees, before.MayPrint));
        Assert.True(result.IsSaved);
        var after = (await PrivacyAsync(admin)).Fields.Single(f => f.CustomFieldDefinitionId == definitionId);
        Assert.Contains(viewer, after.RoleIds);
        Assert.Equal(2, after.RoleIds.Count);
        Assert.True(after.MayPrint);
    }

    [Fact]
    public async Task A_draft_that_names_a_field_twice_is_refused_and_adds_no_second_row()
    {
        var church = await NewChurchAsync();
        int definitionId;
        await using (var context = church.Context())
        {
            var definition = new CustomFieldDefinition { Name = "Allergies", DataType = CustomFieldDataType.Text };
            context.CustomFieldDefinitions.Add(definition);
            await context.SaveChangesAsync();
            definitionId = definition.Id;
        }

        var admin = CallAsAdmin(church);
        var settings = await PrivacyAsync(admin);
        var custom = settings.Fields.Single(f => f.CustomFieldDefinitionId == definitionId);

        var result = await SaveAsync(admin, new PrivacySettingsDraft(false, settings.Fields.Append(custom with { MayPrint = true }).ToList()));

        Assert.False(result.IsSaved);
        await using var check = church.Context();
        Assert.Equal(0, await check.FieldPrivacies.CountAsync(f => f.CustomFieldDefinitionId == definitionId));
    }

    [Fact]
    public async Task A_field_ticked_for_a_Role_is_seen_by_it_and_absent_again_once_unticked()
    {
        var church = await NewChurchAsync();
        var person = await church.AddPersonAsync("Olga", "Ashdown");
        await AddCircumstanceAsync(church, person, "Home bound");
        var viewerLogin = await AddLoginAsync(church, "viewer@example.org");
        var viewerRole = await RoleIdAsync(church, "Viewer");
        var admin = CallAsAdmin(church);
        var settings = await PrivacyAsync(admin);

        Assert.Empty((await Call(church, viewerLogin).GetRequiredService<IGetPersonService>().GetAsync(person))!.Circumstances);
        await SaveAsync(admin, With(settings, BuiltInField.Circumstance, f => f with { RoleIds = [.. f.RoleIds, viewerRole] }));
        var opened = (await Call(church, viewerLogin).GetRequiredService<IGetPersonService>().GetAsync(person))!.Circumstances;
        await SaveAsync(admin, With(await PrivacyAsync(admin), BuiltInField.Circumstance, f => f with { RoleIds = f.RoleIds.Where(id => id != viewerRole).ToList() }));
        var closed = (await Call(church, viewerLogin).GetRequiredService<IGetPersonService>().GetAsync(person))!.Circumstances;

        Assert.Equal(["Home bound"], opened.Select(c => c.Name).ToArray());
        Assert.Empty(closed);
    }

    [Fact]
    public async Task A_Coordinator_with_the_Viewer_Role_sees_a_closed_field_only_for_their_Teams_Persons_and_only_while_the_column_is_ticked()
    {
        var small = await SmallChurchAsync();
        var church = small.Church;
        var quin = await church.AddPersonAsync("Quin", "Copperfield");
        var weCare = await church.TeamIdAsync("We Care Committee");
        await using (var context = church.Context())
        {
            var team = await context.Teams.Include(t => t.Caregivers).SingleAsync(t => t.Id == weCare);
            team.Caregivers.Add(new Domain.Settings.TeamCaregiver { PersonId = quin, Position = 1 });
            team.CoordinatorId = quin;
            await context.SaveChangesAsync();
        }

        // Cora is home bound, which We Care's Rule covers. Alma has a Circumstance that no Rule of Quin's Team covers.
        await AddCircumstanceAsync(church, small.Alma, "New baby");
        var quinLogin = await AddLoginAsync(church, "quin@example.org", personId: quin);
        var admin = CallAsAdmin(church);
        async Task<(string[] OnTeam, string[] OffTeam)> SeenAsync()
        {
            var scope = Call(church, quinLogin);
            var on = (await scope.GetRequiredService<IGetPersonService>().GetAsync(small.Cora))!.Circumstances.Select(c => c.Name).ToArray();
            var off = (await scope.GetRequiredService<IGetPersonService>().GetAsync(small.Alma))!.Circumstances.Select(c => c.Name).ToArray();
            return (on, off);
        }

        var started = await SeenAsync();
        await SaveAsync(admin, With(await PrivacyAsync(admin), BuiltInField.Circumstance, f => f with { TeamCoordinatorSees = false }));
        var unticked = await SeenAsync();

        Assert.Equal(["Home bound"], started.OnTeam);
        Assert.Empty(started.OffTeam);
        Assert.Empty(unticked.OnTeam);
        Assert.Empty(unticked.OffTeam);
    }

    [Fact]
    public async Task The_Admin_cannot_be_removed_from_a_field_and_the_Admin_column_is_ignored_when_saving()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);
        var adminRole = await RoleIdAsync(church, "Admin");
        var settings = await PrivacyAsync(admin);

        var result = await SaveAsync(admin, new PrivacySettingsDraft(false, settings.Fields.Select(f => f with { RoleIds = [] }).ToList()));

        Assert.True(result.IsSaved);
        Assert.All((await PrivacyAsync(admin)).Fields, f => Assert.Equal([adminRole], f.RoleIds.ToArray()));
        var visibility = await admin.GetRequiredService<IGetFieldVisibilityService>().GetAsync(FieldContext.Screen);
        Assert.True(visibility.Mood && visibility.Reason && visibility.Circumstance && visibility.SensitiveInFull);
    }

    [Fact]
    public async Task A_field_unticked_for_print_is_saved_as_not_printable_and_ticking_it_prints_it()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);
        var settings = await PrivacyAsync(admin);

        await SaveAsync(admin, With(settings, BuiltInField.Reason, f => f with { MayPrint = false }));
        await SaveAsync(admin, With(await PrivacyAsync(admin), BuiltInField.Mood, f => f with { MayPrint = true }));

        var after = await PrivacyAsync(admin);
        Assert.False(Row(after, BuiltInField.Reason).MayPrint);
        Assert.True(Row(after, BuiltInField.Mood).MayPrint);
        var print = await admin.GetRequiredService<IGetFieldVisibilityService>().GetAsync(FieldContext.Print);
        Assert.True(print.Mood);
        Assert.False(print.Reason);
    }

    [Fact]
    public async Task Notes_are_off_for_a_new_church_and_turning_them_on_and_off_again_keeps_the_Note_rows_ticks()
    {
        var church = await NewChurchAsync();
        var admin = CallAsAdmin(church);
        var viewerRole = await RoleIdAsync(church, "Viewer");
        var visibility = admin.GetRequiredService<IGetFieldVisibilityService>();
        Assert.False((await visibility.GetAsync(FieldContext.Screen)).NotesEnabled);

        var settings = await PrivacyAsync(admin);
        await SaveAsync(admin, With(settings, BuiltInField.Note, f => f with { RoleIds = [.. f.RoleIds, viewerRole] }) with { NotesEnabled = true });
        var on = await PrivacyAsync(admin);
        await SaveAsync(admin, DraftOf(on) with { NotesEnabled = false });
        var off = await PrivacyAsync(admin);
        // While notes are off nobody sees a note, the Admin included, though the Note row keeps its ticks.
        Assert.False((await admin.GetRequiredService<IGetFieldVisibilityService>().GetAsync(FieldContext.Screen)).Note);
        await SaveAsync(admin, DraftOf(off) with { NotesEnabled = true });
        var again = await PrivacyAsync(admin);

        Assert.True(on.NotesEnabled);
        Assert.False(off.NotesEnabled);
        Assert.Contains(viewerRole, Row(off, BuiltInField.Note).RoleIds);
        Assert.Equal(Row(on, BuiltInField.Note).RoleIds, Row(again, BuiltInField.Note).RoleIds);
        Assert.True(again.NotesEnabled);
    }

    [Fact]
    public async Task A_removed_Role_is_no_longer_a_column_and_a_Role_or_Custom_field_that_is_not_there_is_refused()
    {
        var church = await NewChurchAsync();
        var other = await NewChurchAsync("Another Church");
        var elder = await AddCustomRoleAsync(church, "Elder", Permission.SeeCareLists);
        var admin = CallAsAdmin(church);
        var settings = await PrivacyAsync(admin);

        var theirViewer = await RoleIdAsync(other, "Viewer");
        var theirRole = await SaveAsync(admin, With(settings, BuiltInField.Mood, f => f with { RoleIds = [.. f.RoleIds, theirViewer] }));
        var strayField = await SaveAsync(admin, new PrivacySettingsDraft(false, [.. settings.Fields, new PrivacyField(null, 99999, "Nothing", [], false, false)]));
        var bothFields = await SaveAsync(admin, new PrivacySettingsDraft(false, [new PrivacyField(BuiltInField.Mood, 1, "Mood", [], false, false)]));
        await using (var context = church.Context())
        {
            (await context.Roles.SingleAsync(r => r.Id == elder)).IsDeleted = true;
            await context.SaveChangesAsync();
        }

        Assert.False(theirRole.IsSaved);
        Assert.False(strayField.IsSaved);
        Assert.False(bothFields.IsSaved);
        Assert.Equal(["Admin", "Viewer"], (await PrivacyAsync(admin)).Roles.Select(r => r.Name).ToArray());
    }

    [Fact]
    public async Task Another_churchs_settings_are_never_changed()
    {
        var church = await NewChurchAsync();
        var other = await NewChurchAsync("Another Church");
        var admin = CallAsAdmin(church);

        var mine = await PrivacyAsync(admin);
        await SaveAsync(admin, DraftOf(mine) with { NotesEnabled = true, Fields = mine.Fields.Select(f => f with { MayPrint = true }).ToList() });

        var theirs = await PrivacyAsync(CallAsAdmin(other));
        Assert.False(theirs.NotesEnabled);
        Assert.Contains(theirs.Fields, f => !f.MayPrint);
    }

    [Fact]
    public async Task Every_Privacy_Service_refuses_a_Viewer_a_custom_Role_and_a_Coordinator()
    {
        var church = await NewChurchAsync();
        var settings = await PrivacyAsync(CallAsAdmin(church));

        foreach (var (who, scope) in await NotAdminsAsync(church))
        {
            var calls = new Dictionary<string, Func<Task>>
            {
                ["get"] = () => scope.GetRequiredService<IGetPrivacySettingsService>().GetAsync(),
                ["save"] = () => SaveAsync(scope, DraftOf(settings) with { NotesEnabled = true }),
            };

            foreach (var (name, call) in calls)
            {
                var refusal = await Record.ExceptionAsync(call);
                Assert.True(refusal is NotPermittedException, $"{who} calling {name} was not refused.");
            }
        }

        Assert.False((await PrivacyAsync(CallAsAdmin(church))).NotesEnabled);
    }
}
