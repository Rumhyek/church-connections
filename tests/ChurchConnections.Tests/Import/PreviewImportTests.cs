using ChurchConnections.Abstractions.Import;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Import;

/// <summary>What an Import says it would do, which must never be more or less than it then does.</summary>
public class PreviewImportTests : ImportTest
{
    [Fact]
    public async Task A_first_Import_into_an_empty_directory_reports_everyone_as_new()
    {
        var church = await NewChurchAsync();
        var preview = await AdminSession(church).PreviewAsync(Csv(Header, FourPersons));

        Assert.Equal(["Ada Quillfeather", "Bram Quillfeather", "Cora Thistledown", "Dov Underhill"], preview.NewPersons.Select(p => p.Name));
        Assert.Empty(preview.ChangedPersons);
        Assert.Empty(preview.NoLongerPresent);
        Assert.True(preview.CanConfirm);
        Assert.False(preview.ChangesNothing);
    }

    [Fact]
    public async Task The_same_file_again_reports_nothing_new_nothing_changed_and_nobody_missing()
    {
        var (_, admin) = await ChurchWithFourPersonsAsync();
        var preview = await admin.PreviewAsync(Csv(Header, FourPersons));

        Assert.Empty(preview.NewPersons);
        Assert.Empty(preview.ChangedPersons);
        Assert.Empty(preview.NoLongerPresent);
        Assert.True(preview.ChangesNothing);
    }

    [Fact]
    public async Task A_changed_address_reports_each_member_of_that_Household_as_changed_naming_the_field()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        var rows = FourPersons.Select(r => r.Replace("1 Lantern Row", "9 Orchard Mews")).ToArray();

        var preview = await admin.PreviewAsync(Csv(Header, rows));

        Assert.Equal(["Ada Quillfeather", "Bram Quillfeather"], preview.ChangedPersons.Select(p => p.Name));
        Assert.All(preview.ChangedPersons, p => Assert.Equal(["Address"], p.ChangedFields));
        Assert.Equal((await PersonAsync(church, "P100")).Id, preview.ChangedPersons[0].PersonId);
    }

    [Fact]
    public async Task A_changed_phone_names_the_field_and_a_changed_status_names_that_instead()
    {
        var (_, admin) = await ChurchWithFourPersonsAsync();
        var rows = FourPersons.Select(r => r.Replace("555-0103", "555-0199").Replace("P102,Cora,Thistledown,555-0102,,H2,Thistledown,2 Marrow Lane,Regular attender", "P102,Cora,Thistledown,555-0102,,H2,Thistledown,2 Marrow Lane,Member")).ToArray();

        var preview = await admin.PreviewAsync(Csv(Header, rows));

        Assert.Equal(["Phone"], preview.ChangedPersons.Single(p => p.Name == "Dov Underhill").ChangedFields);
        Assert.Equal(["Membership status"], preview.ChangedPersons.Single(p => p.Name == "Cora Thistledown").ChangedFields);
    }

    [Fact]
    public async Task A_row_with_a_new_person_ID_is_new_even_with_the_name_of_someone_held()
    {
        var (_, admin) = await ChurchWithFourPersonsAsync();
        var preview = await admin.PreviewAsync(Csv(Header, FourPersons.Append("P200,Ada,Quillfeather,,,H4,Quillfeather,5 Elm Close,Member").ToArray()));

        Assert.Equal(["Ada Quillfeather"], preview.NewPersons.Select(p => p.Name));
        Assert.Empty(preview.ChangedPersons);
    }

    [Fact]
    public async Task A_Person_absent_from_the_file_is_reported_as_no_longer_present()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        var preview = await admin.PreviewAsync(Csv(Header, FourPersons.Take(3).ToArray()));

        var gone = Assert.Single(preview.NoLongerPresent);
        Assert.Equal("Dov Underhill", gone.Name);
        Assert.Equal((await PersonAsync(church, "P103")).Id, gone.PersonId);
        Assert.Empty(preview.NewPersons);
    }

    [Fact]
    public async Task A_row_with_no_person_ID_and_two_rows_sharing_one_are_unusable_and_stop_confirming()
    {
        var (_, admin) = await ChurchWithFourPersonsAsync();
        var rows = new[]
        {
            ",Eve,Nobody,,,H5,Nobody,6 Oak Walk,Member",
            "P300,Fay,Twin,,,H6,Twin,7 Ash Walk,Member",
            "P300,Gus,Twin,,,H6,Twin,7 Ash Walk,Child",
            FourPersons[0], FourPersons[1], FourPersons[2], FourPersons[3],
        };

        var preview = await admin.PreviewAsync(Csv(Header, rows));

        Assert.Equal([2, 3, 4], preview.UnusableRows.Select(r => r.RowNumber));
        Assert.Contains("no person ID", preview.UnusableRows[0].Reason);
        Assert.Contains("row 4", preview.UnusableRows[1].Reason);
        Assert.Contains("row 3", preview.UnusableRows[2].Reason);
        Assert.False(preview.CanConfirm);
        // The two rows that share an ID are not "new Persons": nothing from them is used.
        Assert.Empty(preview.NewPersons);
        // Nobody looks missing because of a bad row elsewhere.
        Assert.Empty(preview.NoLongerPresent);
    }

    [Fact]
    public async Task A_row_for_a_Person_an_Admin_removed_is_unusable_and_does_not_bring_them_back()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        await using (var context = church.Context())
        {
            var removed = await context.Persons.SingleAsync(p => p.SourcePersonId == "P103");
            removed.IsDeleted = true;
            await context.SaveChangesAsync();
        }

        var rows = FourPersons.Select(r => r.StartsWith("P103", StringComparison.Ordinal) ? r.Replace("Dov", "David") : r).ToArray();
        var preview = await admin.PreviewAsync(Csv(Header, rows));

        var unusable = Assert.Single(preview.UnusableRows);
        Assert.Equal(5, unusable.RowNumber);
        Assert.Contains("removed", unusable.Reason);
        Assert.Empty(preview.ChangedPersons);
        Assert.Empty(preview.NewPersons);
        Assert.Empty(preview.NoLongerPresent);
        Assert.False(preview.CanConfirm);
        var after = await PersonAsync(church, "P103");
        Assert.True(after.IsDeleted);
        Assert.Equal("Dov", after.FirstName);
    }

    [Fact]
    public async Task A_file_with_no_column_for_the_person_ID_is_refused_in_words()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var read = await admin.ReadAsync(Csv(Header, FourPersons));

        var preview = await admin.Scope.GetRequiredService<IPreviewImportService>()
            .PreviewAsync(Session.RequestFor(read, null, ("Person ID", ImportTarget.DoNotBringIn)));

        Assert.Contains("person ID", preview.Problem);
        Assert.False(preview.CanConfirm);
        Assert.Empty(preview.NewPersons);
    }

    [Fact]
    public async Task Two_columns_going_into_one_field_is_a_problem()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var preview = await admin.PreviewAsync(Csv(Header, FourPersons), null, ("Household", ImportTarget.Standard(StandardImportField.Address)));
        Assert.Contains("Two columns go into Address", preview.Problem);
    }

    [Fact]
    public async Task Previewing_writes_nothing()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var rows = FourPersons.Append("P400,Hal,Newcomer,,,H7,Newcomer,8 Birch Way,Member").ToArray();

        await admin.PreviewAsync(Csv(Header + ",Envelope", rows.Select(r => r + ",E1").ToArray()), null, ("Envelope", ImportTarget.NewCustomField));

        await using var context = church.Context();
        Assert.Empty(await context.Persons.IncludingDeleted().ToListAsync());
        Assert.Empty(await context.Households.IncludingDeleted().ToListAsync());
        Assert.Empty(await context.CustomFieldDefinitions.ToListAsync());
        Assert.Empty(await context.ImportRuns.ToListAsync());
        Assert.Empty(await context.ImportColumnMappings.ToListAsync());
        Assert.Empty(await context.ImportFlags.ToListAsync());
    }

    [Fact]
    public async Task A_status_text_that_lands_on_no_status_is_listed_and_stops_confirming_until_chosen()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var rows = new[] { "P1,Ada,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Visitor" };

        var preview = await admin.PreviewAsync(Csv(Header, rows));
        Assert.Equal(["Visitor"], preview.UnplacedStatusValues);
        Assert.False(preview.CanConfirm);

        var attender = await church.MembershipStatusIdAsync("Regular attender");
        var chosen = await admin.PreviewAsync(Csv(Header, rows), [new ImportStatusChoice("Visitor", attender)]);
        Assert.Empty(chosen.UnplacedStatusValues);
        Assert.True(chosen.CanConfirm);
    }

    [Fact]
    public async Task A_held_file_that_is_gone_is_refused_and_another_church_cannot_use_it()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var read = await admin.ReadAsync(Csv(Header, FourPersons));
        var other = await NewChurchAsync("Another Invented Church");

        await Assert.ThrowsAsync<InvalidImportException>(() =>
            AdminSession(other).Scope.GetRequiredService<IPreviewImportService>().PreviewAsync(Session.RequestFor(read)));

        Clock.Advance(TimeSpan.FromMinutes(31));
        await Assert.ThrowsAsync<InvalidImportException>(() =>
            admin.Scope.GetRequiredService<IPreviewImportService>().PreviewAsync(Session.RequestFor(read)));
    }

    [Fact]
    public async Task An_abandoned_file_is_discarded()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var read = await admin.ReadAsync(Csv(Header, FourPersons));

        await admin.Scope.GetRequiredService<IAbandonImportService>().AbandonAsync(read.PendingImportId!);

        await Assert.ThrowsAsync<InvalidImportException>(() =>
            admin.Scope.GetRequiredService<IPreviewImportService>().PreviewAsync(Session.RequestFor(read)));
    }
}
