using ChurchConnections.Abstractions.Import;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Import;
using ChurchConnections.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Import;

/// <summary>What happens to the directory when an Import is confirmed.</summary>
public class ConfirmImportTests : ImportTest
{
    [Fact]
    public async Task The_directory_afterwards_matches_the_file()
    {
        var church = await NewChurchAsync();
        var done = await AdminSession(church).ConfirmAsync(Csv(Header, FourPersons), null);

        Assert.Equal((4, 0, 0), (done.NewCount, done.ChangedCount, done.NoLongerPresentCount));
        var persons = await PersonsAsync(church);
        Assert.Equal(4, persons.Count);

        var ada = persons.Single(p => p.SourcePersonId == "P100");
        Assert.Equal(("Ada", "Quillfeather", "555-0101", "ada@example.org"), (ada.FirstName, ada.LastName, ada.Phone, ada.Email));
        Assert.Equal("Member", ada.MembershipStatus!.Name);
        Assert.Equal(new DateOnly(2026, 12, 20), ada.MembershipStatusSetOn);
        Assert.Equal(("Quillfeather", "1 Lantern Row", "H1"), (ada.Household!.Name, ada.Household.Address, ada.Household.SourceHouseholdKey));
        Assert.Null(persons.Single(p => p.SourcePersonId == "P101").Phone);

        // Ada and Bram share one Household; the others have their own.
        Assert.Equal(ada.HouseholdId, persons.Single(p => p.SourcePersonId == "P101").HouseholdId);
        Assert.Equal(3, persons.Select(p => p.HouseholdId).Distinct().Count());
    }

    private const string BirthHeader = Header + ",Birth date";

    [Fact]
    public async Task A_birth_date_column_is_brought_in_changed_by_the_Source_system_cleared_when_blank_and_shown_on_the_Person_page()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var rows = new[]
        {
            "P100,Ada,Quillfeather,555-0101,ada@example.org,H1,Quillfeather,1 Lantern Row,Member,1950-03-27",
            "P101,Bram,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Child,11/2/2015",
            "P102,Cora,Thistledown,555-0102,,H2,Thistledown,2 Marrow Lane,Regular attender,",
        };

        await admin.ConfirmAsync(Csv(BirthHeader, rows));

        var persons = await PersonsAsync(church);
        Assert.Equal(new DateOnly(1950, 3, 27), persons.Single(p => p.SourcePersonId == "P100").BirthDate);
        Assert.Equal(new DateOnly(2015, 11, 2), persons.Single(p => p.SourcePersonId == "P101").BirthDate);
        Assert.Null(persons.Single(p => p.SourcePersonId == "P102").BirthDate);
        var page = await AsAdmin(church).GetRequiredService<Abstractions.Person.IGetPersonService>().GetAsync(persons.Single(p => p.SourcePersonId == "P100").Id);
        Assert.Equal(new DateOnly(1950, 3, 27), page!.BirthDate);

        // The Source system is master: a changed date is reported and written, and a blank one clears it.
        var changedRows = new[] { rows[0].Replace("1950-03-27", "1950-03-28"), rows[1].Replace("11/2/2015", ""), rows[2] };
        var preview = await admin.PreviewAsync(Csv(BirthHeader, changedRows));
        Assert.Equal(2, preview.ChangedPersons.Count);
        Assert.All(preview.ChangedPersons, c => Assert.Contains("Birth date", c.ChangedFields));
        await admin.ConfirmAsync(Csv(BirthHeader, changedRows));
        persons = await PersonsAsync(church);
        Assert.Equal(new DateOnly(1950, 3, 28), persons.Single(p => p.SourcePersonId == "P100").BirthDate);
        Assert.Null(persons.Single(p => p.SourcePersonId == "P101").BirthDate);
    }

    [Fact]
    public async Task A_row_with_a_birth_date_that_is_not_a_date_in_the_past_is_unusable_and_stops_confirming()
    {
        var church = await NewChurchAsync();
        var rows = new[]
        {
            "P100,Ada,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Member,not a date",
            "P101,Bram,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Child,2999-01-01",
            "P102,Cora,Thistledown,,,H2,Thistledown,2 Marrow Lane,Regular attender,2001-05-06",
        };

        var preview = await AdminSession(church).PreviewAsync(Csv(BirthHeader, rows));

        Assert.Equal([2, 3], preview.UnusableRows.Select(r => r.RowNumber));
        Assert.Contains("birth date", preview.UnusableRows[0].Reason);
        Assert.False(preview.CanConfirm);
        Assert.Equal(["Cora Thistledown"], preview.NewPersons.Select(p => p.Name));
    }

    [Fact]
    public async Task Running_the_same_file_twice_leaves_the_directory_unchanged_and_records_a_second_Import_of_nothing()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        var before = await PersonsAsync(church);

        var again = await admin.ConfirmAsync(Csv(Header, FourPersons));

        Assert.Equal((0, 0, 0), (again.NewCount, again.ChangedCount, again.NoLongerPresentCount));
        var after = await PersonsAsync(church);
        Assert.Equal(before.Select(p => (p.Id, p.HouseholdId, p.FirstName, p.MembershipStatusId)), after.Select(p => (p.Id, p.HouseholdId, p.FirstName, p.MembershipStatusId)));
        await using var context = church.Context();
        Assert.Equal(3, await context.Households.CountAsync());
    }

    [Fact]
    public async Task A_Person_whose_name_changed_but_whose_ID_did_not_is_updated_not_added()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        var idBefore = (await PersonAsync(church, "P102")).Id;
        var rows = FourPersons.Select(r => r.Replace("Cora,Thistledown", "Cora,Thistledown-Marsh")).ToArray();

        var done = await admin.ConfirmAsync(Csv(Header, rows));

        Assert.Equal((0, 1, 0), (done.NewCount, done.ChangedCount, done.NoLongerPresentCount));
        var cora = await PersonAsync(church, "P102");
        Assert.Equal((idBefore, "Thistledown-Marsh"), (cora.Id, cora.LastName));
        Assert.Equal(4, (await PersonsAsync(church)).Count);
    }

    [Fact]
    public async Task Two_different_Persons_with_the_same_name_and_different_IDs_stay_two_Persons()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        await admin.ConfirmAsync(Csv(Header,
            "P1,Sam,Rivermead,,,H1,Rivermead,1 Lantern Row,Member",
            "P2,Sam,Rivermead,,,H2,Rivermead,2 Marrow Lane,Member"));

        var persons = await PersonsAsync(church);
        Assert.Equal(2, persons.Count);
        Assert.NotEqual(persons[0].HouseholdId, persons[1].HouseholdId);
    }

    [Fact]
    public async Task A_Person_no_longer_present_is_kept_with_their_history_and_flagged()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        var dov = await PersonAsync(church, "P103");
        var caregiver = (await PersonAsync(church, "P100")).Id;
        var teamId = await church.AddTeamAsync("Another Team", Abstractions.Settings.TeamType.Committee, dov.Id, caregiver);
        var connectionId = await church.AddConnectionAsync(caregiver, teamId, new DateOnly(2026, 11, 1), dov.Id);

        var done = await admin.ConfirmAsync(Csv(Header, FourPersons.Take(3).ToArray()));

        Assert.Equal((0, 0, 1), (done.NewCount, done.ChangedCount, done.NoLongerPresentCount));
        await using var context = church.Context();
        var kept = await context.Persons.SingleAsync(p => p.Id == dov.Id);
        Assert.False(kept.IsDeleted);
        Assert.True(await context.Connections.AnyAsync(c => c.Id == connectionId));
        Assert.True(await context.TeamCaregivers.AnyAsync(c => c.PersonId == dov.Id));
        var flag = await context.ImportFlags.SingleAsync();
        Assert.Equal((dov.Id, ImportFlagReason.NoLongerInSourceSystem, null), (flag.PersonId, flag.Reason, flag.ClearedAt));
        Assert.Equal(done.ImportId, flag.ImportRunId);
    }

    [Fact]
    public async Task A_Person_still_missing_next_time_keeps_one_flag_raised_by_the_latest_Import_and_a_Person_who_returns_has_it_cleared()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        await admin.ConfirmAsync(Csv(Header, FourPersons.Take(3).ToArray()));
        var second = await admin.ConfirmAsync(Csv(Header, FourPersons.Take(3).ToArray()));

        await using (var context = church.Context())
        {
            var flag = await context.ImportFlags.SingleAsync();
            Assert.Equal(second.ImportId, flag.ImportRunId);
            Assert.Null(flag.ClearedAt);
        }

        Clock.Advance(TimeSpan.FromDays(3));
        var back = await admin.ConfirmAsync(Csv(Header, FourPersons));

        Assert.Equal((0, 0, 0), (back.NewCount, back.ChangedCount, back.NoLongerPresentCount));
        await using var after = church.Context();
        Assert.Equal(Clock.GetUtcNow(), (await after.ImportFlags.SingleAsync()).ClearedAt);
    }

    [Fact]
    public async Task An_Admin_setting_the_status_of_a_flagged_Person_clears_the_flag()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        await admin.ConfirmAsync(Csv(Header, FourPersons.Take(3).ToArray()));
        var dov = await PersonAsync(church, "P103");

        var set = new Domain.PersonPage.SetMembershipStatusService(
            admin.Scope.GetRequiredService<IDbContextFactory<ChurchConnectionsContext>>(),
            admin.Scope.GetRequiredService<Domain.Settings.IAuthorizeActionProcessor>(), Clock);
        await set.SetAsync(dov.Id, await church.MembershipStatusIdAsync("Moved away"));

        await using var context = church.Context();
        Assert.NotNull((await context.ImportFlags.SingleAsync()).ClearedAt);
    }

    [Fact]
    public async Task A_Person_who_moved_to_another_Household_moves_here_too_and_keeps_their_history()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        var bram = await PersonAsync(church, "P101");
        var caregiver = (await PersonAsync(church, "P100")).Id;
        var teamId = await church.AddTeamAsync("Another Team", Abstractions.Settings.TeamType.Committee, caregiver);
        var connectionId = await church.AddConnectionAsync(caregiver, teamId, new DateOnly(2026, 11, 1), bram.Id);
        var rows = FourPersons.Select(r => r.StartsWith("P101") ? "P101,Bram,Quillfeather,,,H3,Underhill,3 Fennel Court,Child" : r).ToArray();

        var preview = await admin.PreviewAsync(Csv(Header, rows));
        Assert.Equal(["Household"], preview.ChangedPersons.Single().ChangedFields);
        await admin.ConfirmAsync(Csv(Header, rows));

        var moved = await PersonAsync(church, "P101");
        Assert.Equal((await PersonAsync(church, "P103")).HouseholdId, moved.HouseholdId);
        Assert.Equal(bram.Id, moved.Id);
        await using var context = church.Context();
        Assert.True(await context.Connections.AnyAsync(c => c.Id == connectionId));
        // The Household left with fewer Persons is not deleted, nor is one left with none.
        Assert.False((await PersonAsync(church, "P100")).Household!.IsDeleted);
    }

    [Fact]
    public async Task A_Household_left_with_no_Persons_is_not_deleted()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        var oldHouseholdId = (await PersonAsync(church, "P103")).HouseholdId;
        var rows = FourPersons.Select(r => r.StartsWith("P103") ? "P103,Dov,Underhill,555-0103,,H1,Quillfeather,1 Lantern Row,Member" : r).ToArray();

        await admin.ConfirmAsync(Csv(Header, rows));

        await using var context = church.Context();
        var left = await context.Households.IncludingDeleted().SingleAsync(h => h.Id == oldHouseholdId);
        Assert.False(left.IsDeleted);
    }

    [Fact]
    public async Task A_new_column_chosen_as_a_new_Custom_field_makes_one_definition_and_a_value_per_Person_with_one()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var rows = new[]
        {
            "P1,Ada,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Member,E101",
            "P2,Bram,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Child,",
            "P3,Cora,Thistledown,,,H2,Thistledown,2 Marrow Lane,Member,E103",
        };
        var file = Csv(Header + ",Envelope", rows);

        var preview = await admin.PreviewAsync(file, null, ("Envelope", ImportTarget.NewCustomField));
        Assert.Equal(3, preview.NewPersons.Count);
        await admin.ConfirmAsync(file, null, ("Envelope", ImportTarget.NewCustomField));

        await using var context = church.Context();
        var definition = await context.CustomFieldDefinitions.SingleAsync();
        Assert.Equal(("Envelope", "Envelope"), (definition.Name, definition.SourceColumnName));
        var values = await context.CustomFieldValues.Include(v => v.Person).OrderBy(v => v.Person!.SourcePersonId).ToListAsync();
        Assert.Equal([("P1", "E101"), ("P3", "E103")], values.Select(v => (v.Person!.SourcePersonId, v.Value)));

        // Next month the same column goes to the same Custom field, and a changed value is a change.
        var next = Csv(Header + ",Envelope", rows.Select(r => r.Replace("E103", "E999")).ToArray());
        var again = await admin.PreviewAsync(next);
        Assert.Equal("Cora Thistledown", again.ChangedPersons.Single().Name);
        Assert.Equal(["Envelope"], again.ChangedPersons.Single().ChangedFields);
        Assert.Equal(1, await church.Context().CustomFieldDefinitions.CountAsync());
    }

    [Fact]
    public async Task A_new_Custom_field_is_not_created_when_the_Import_is_only_previewed_or_refused()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var rows = new[] { "P1,Ada,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Visitor,E101" };
        var file = Csv(Header + ",Envelope", rows);

        var refusal = await Record.ExceptionAsync(() => admin.ConfirmAsync(file, null, ("Envelope", ImportTarget.NewCustomField)));

        Assert.IsType<InvalidImportException>(refusal);
        await using var context = church.Context();
        Assert.Empty(await context.CustomFieldDefinitions.ToListAsync());
        Assert.Empty(await context.Persons.ToListAsync());
    }

    [Fact]
    public async Task The_mapping_is_remembered_and_the_Import_is_recorded_with_its_counts_Login_and_file_name()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var done = await admin.ConfirmAsync(Csv(Header, FourPersons), null, ("Household", ImportTarget.DoNotBringIn));

        Assert.Equal((4, 0, 0, "people-export.csv", new DateOnly(2026, 12, 20)), (done.NewCount, done.ChangedCount, done.NoLongerPresentCount, done.FileName, done.On));
        await using var context = church.Context();
        var run = await context.ImportRuns.SingleAsync();
        Assert.Equal(church.AdminLoginId, run.RanByLoginId);
        var remembered = await context.ImportColumnMappings.ToListAsync();
        Assert.Equal(9, remembered.Count);
        Assert.Equal(StandardImportField.Address, remembered.Single(m => m.ColumnName == "Address").StandardField);
        Assert.Null(remembered.Single(m => m.ColumnName == "Household").StandardField);

        // A column left out is remembered as left out, so it is not offered as new again.
        var next = await admin.ReadAsync(Csv(Header, FourPersons));
        var household = next.Columns.Single(c => c.Name == "Household");
        Assert.Equal((ImportTarget.DoNotBringIn, false), (household.Target, household.IsNew));
    }

    [Fact]
    public async Task A_failure_partway_leaves_the_directory_exactly_as_it_was()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        var before = await PersonsAsync(church);

        // A Household an Admin removed still holds its key, which no other Household may take: the database refuses the new one,
        // after the file's other changes and additions have been made in memory.
        await using (var context = church.Context())
        {
            context.Households.Add(new Household { Name = "Removed", SourceHouseholdKey = "H9", IsDeleted = true });
            await context.SaveChangesAsync();
        }

        var rows = FourPersons.Select(r => r.Replace("1 Lantern Row", "9 Orchard Mews")).Append("P500,Hal,Newcomer,,,H9,Newcomer,8 Birch Way,Member").ToArray();
        await Assert.ThrowsAsync<DbUpdateException>(() => admin.ConfirmAsync(Csv(Header, rows)));

        var after = await PersonsAsync(church);
        Assert.Equal(before.Select(p => (p.Id, p.HouseholdId)), after.Select(p => (p.Id, p.HouseholdId)));
        await using var check = church.Context();
        Assert.Equal("1 Lantern Row", (await PersonAsync(church, "P100")).Household!.Address);
        Assert.Equal(1, await check.ImportRuns.CountAsync());
    }

    [Fact]
    public async Task A_status_text_lands_on_its_status_and_keeps_landing_there_after_the_status_is_renamed()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        await admin.ConfirmAsync(Csv(Header, "P1,Ada,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Member"));
        var memberId = await church.MembershipStatusIdAsync("Member");
        Assert.Equal(memberId, (await PersonAsync(church, "P1")).MembershipStatusId);

        await using (var context = church.Context())
        {
            (await context.MembershipStatuses.SingleAsync(s => s.Id == memberId)).Name = "Full member";
            await context.SaveChangesAsync();
        }

        var preview = await admin.PreviewAsync(Csv(Header,
            "P1,Ada,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Member",
            "P2,Bram,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Member"));
        Assert.Empty(preview.UnplacedStatusValues);
        Assert.Empty(preview.ChangedPersons);

        await admin.ConfirmAsync(Csv(Header,
            "P1,Ada,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Member",
            "P2,Bram,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Member"));
        Assert.Equal("Full member", (await PersonAsync(church, "P2")).MembershipStatus!.Name);
    }

    [Fact]
    public async Task A_status_the_Admin_chose_for_an_unrecognised_text_is_remembered_by_the_status_and_not_its_name()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var attender = await church.MembershipStatusIdAsync("Regular attender");
        var row = "P1,Ada,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Visitor";
        await admin.ConfirmAsync(Csv(Header, row), [new ImportStatusChoice("Visitor", attender)]);

        await using (var context = church.Context())
        {
            (await context.MembershipStatuses.SingleAsync(s => s.Id == attender)).Name = "Attender";
            await context.SaveChangesAsync();
        }

        var preview = await admin.PreviewAsync(Csv(Header, row, "P2,Bram,Quillfeather,,,H1,Quillfeather,1 Lantern Row,visitor"));
        Assert.Empty(preview.UnplacedStatusValues);
        await admin.ConfirmAsync(Csv(Header, row, "P2,Bram,Quillfeather,,,H1,Quillfeather,1 Lantern Row,visitor"));
        Assert.Equal("Attender", (await PersonAsync(church, "P2")).MembershipStatus!.Name);
    }

    [Fact]
    public async Task Confirming_refuses_a_file_with_unusable_rows_and_changes_nothing()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);

        await Assert.ThrowsAsync<InvalidImportException>(() =>
            admin.ConfirmAsync(Csv(Header, FourPersons[0], ",Eve,Nobody,,,H5,Nobody,6 Oak Walk,Member")));

        await using var context = church.Context();
        Assert.Empty(await context.Persons.ToListAsync());
        Assert.Empty(await context.ImportRuns.ToListAsync());
    }

    [Fact]
    public async Task What_an_Import_does_not_write_is_left_alone()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        var ada = await PersonAsync(church, "P100");
        var teamId = await church.TeamIdAsync("We Care Committee");
        var circumstanceTypeId = await church.CircumstanceTypeIdAsync("Home bound");
        await using (var context = church.Context())
        {
            context.Circumstances.Add(new Circumstance { PersonId = ada.Id, CircumstanceTypeId = circumstanceTypeId, StartDate = new DateOnly(2026, 1, 1) });
            await context.SaveChangesAsync();
        }

        var email = await church.Context().Logins.Where(l => l.Id == church.AdminLoginId).Select(l => l.Email).SingleAsync();
        await admin.ConfirmAsync(Csv(Header, FourPersons.Select(r => r.Replace("Ada,Quillfeather,555-0101", "Ada,Quillfeather,555-0777")).ToArray()));

        await using var after = church.Context();
        Assert.Equal(1, await after.Circumstances.CountAsync(c => c.PersonId == ada.Id));
        Assert.Equal(teamId, await after.Teams.Where(t => t.Id == teamId).Select(t => t.Id).SingleAsync());
        Assert.Equal(email, await after.Logins.Where(l => l.Id == church.AdminLoginId).Select(l => l.Email).SingleAsync());
        Assert.Equal("555-0777", (await PersonAsync(church, "P100")).Phone);
    }

    [Fact]
    public async Task A_Membership_status_an_Import_text_maps_to_cannot_be_removed_in_Lists()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var lists = admin.Scope.GetRequiredService<Abstractions.Settings.IGetListsService>();
        Assert.True((await lists.GetAsync()).MembershipStatuses.Single(x => x.Name == "Moved away").CanRemove);

        // Nobody holds the status: only the remembered mapping from the text "Moved away" refers to it.
        await admin.ConfirmAsync(Csv(Header, "P1,Ada,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Moved away"));
        await using (var context = church.Context())
        {
            context.Persons.RemoveRange(await context.Persons.ToListAsync());
            await context.SaveChangesAsync();
        }

        Assert.False((await lists.GetAsync()).MembershipStatuses.Single(x => x.Name == "Moved away").CanRemove);
    }
}
