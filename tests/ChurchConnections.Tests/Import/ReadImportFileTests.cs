using System.Text;
using ChurchConnections.Abstractions.Import;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Import;

/// <summary>What the Import makes of an uploaded file before anything is previewed.</summary>
public class ReadImportFileTests : ImportTest
{
    [Fact]
    public async Task A_first_file_gets_the_starting_mapping_for_columns_it_knows()
    {
        var church = await NewChurchAsync();
        var read = await AdminSession(church).ReadAsync(Csv(Header, FourPersons));

        Assert.Null(read.Problem);
        Assert.NotNull(read.PendingImportId);
        Assert.Equal(4, read.RowCount);
        Assert.Equal(ImportTarget.Standard(StandardImportField.SourcePersonId), read.Columns.Single(c => c.Name == "Person ID").Target);
        Assert.Equal(ImportTarget.Standard(StandardImportField.MembershipStatus), read.Columns.Single(c => c.Name == "Status").Target);
        Assert.All(read.Columns, c => Assert.False(c.IsNew));
    }

    [Fact]
    public async Task A_column_not_seen_before_is_marked_new_and_left_out()
    {
        var church = await NewChurchAsync();
        var read = await AdminSession(church).ReadAsync(Csv(Header + ",Envelope", FourPersons.Select(r => r + ",E7").ToArray()));

        var envelope = read.Columns.Single(c => c.Name == "Envelope");
        Assert.True(envelope.IsNew);
        Assert.Equal(ImportTarget.DoNotBringIn, envelope.Target);
        Assert.Contains(read.TargetOptions, o => o.Target == ImportTarget.NewCustomField);
    }

    [Fact]
    public async Task The_mapping_the_Admin_confirmed_is_remembered_for_the_next_file()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var header = "Ref,Given,Family,Cell,Mail,Group,Place,Street,Standing,Envelope";
        var rows = new[] { "R1,Ada,Quillfeather,555-0101,a@example.org,G1,Quillfeather,1 Lantern Row,Member,E7" };
        var first = await admin.ReadAsync(Csv(header, rows));
        Assert.All(first.Columns, c => Assert.True(c.IsNew));

        var request = new ImportRequest(first.PendingImportId!,
        [
            new("Ref", ImportTarget.Standard(StandardImportField.SourcePersonId)), new("Given", ImportTarget.Standard(StandardImportField.FirstName)),
            new("Family", ImportTarget.Standard(StandardImportField.LastName)), new("Cell", ImportTarget.Standard(StandardImportField.Phone)),
            new("Mail", ImportTarget.Standard(StandardImportField.Email)), new("Group", ImportTarget.Standard(StandardImportField.HouseholdKey)),
            new("Place", ImportTarget.DoNotBringIn), new("Street", ImportTarget.Standard(StandardImportField.Address)),
            new("Standing", ImportTarget.Standard(StandardImportField.MembershipStatus)), new("Envelope", ImportTarget.NewCustomField),
        ], []);
        await admin.Scope.GetRequiredService<IConfirmImportService>().ConfirmAsync(request);

        var second = await admin.ReadAsync(Csv(header + ",Birthday", rows.Select(r => r + ",1 Jan").ToArray()));
        Assert.Equal(ImportTarget.Standard(StandardImportField.SourcePersonId), second.Columns.Single(c => c.Name == "Ref").Target);
        Assert.Equal(ImportTarget.DoNotBringIn, second.Columns.Single(c => c.Name == "Place").Target);
        Assert.False(second.Columns.Single(c => c.Name == "Place").IsNew);

        // The column that became a Custom field goes to that same Custom field again, and is now one of the choices.
        var envelope = second.Columns.Single(c => c.Name == "Envelope");
        Assert.Equal(ImportTargetKind.CustomField, envelope.Target.Kind);
        Assert.Contains(second.TargetOptions, o => o.Target == envelope.Target);
        Assert.True(second.Columns.Single(c => c.Name == "Birthday").IsNew);
    }

    [Fact]
    public async Task A_file_that_is_not_a_CSV_is_empty_or_has_no_people_is_refused_with_a_reason()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);

        Assert.Contains("not a CSV", (await admin.ReadAsync(Csv(Header, FourPersons), "people.xlsx")).Problem);
        Assert.Contains("not a CSV", (await admin.ReadAsync([0x50, 0x4B, 0x03, 0x04, 0x00, 0x00, 0x01], "people.csv")).Problem);
        Assert.Contains("empty", (await admin.ReadAsync([], "people.csv")).Problem);
        Assert.Contains("empty", (await admin.ReadAsync(Encoding.UTF8.GetBytes("  \r\n\r\n"), "people.csv")).Problem);
        Assert.Contains("no people below", (await admin.ReadAsync(Csv(Header), "people.csv")).Problem);
        Assert.Contains("more than once", (await admin.ReadAsync(Csv("Person ID,Person ID", "1,2"), "people.csv")).Problem);
        Assert.Contains("no name", (await admin.ReadAsync(Csv("Person ID,,Last Name", "1,2,3"), "people.csv")).Problem);
        Assert.Contains("never closed", (await admin.ReadAsync(Encoding.UTF8.GetBytes("Person ID,First Name\r\nP1,\"Ada"), "people.csv")).Problem);

        var refused = await admin.ReadAsync([], "people.csv");
        Assert.Null(refused.PendingImportId);
    }

    [Fact]
    public async Task Quoted_fields_with_commas_and_line_breaks_a_byte_order_mark_and_other_line_endings_are_read_correctly()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var text = "\uFEFF" + "Person ID,First Name,Last Name,Address,Status\n"
            + "P1,Ada,Quillfeather,\"1 Lantern Row, Apt 2\nSecond line\",Member\r"
            + "P2,Bram,\"Quill \"\"the Owl\"\" feather\",3 Fennel Court,Member\r\n";

        var preview = await admin.PreviewAsync(Encoding.UTF8.GetBytes(text));
        Assert.Null(preview.Problem);
        Assert.Equal(["Ada Quillfeather", "Bram Quill \"the Owl\" feather"], preview.NewPersons.Select(p => p.Name));

        await admin.ConfirmAsync(Encoding.UTF8.GetBytes(text));
        var ada = await PersonAsync(church, "P1");
        Assert.Equal("1 Lantern Row, Apt 2\nSecond line", ada.Household!.Address);
    }

    [Fact]
    public async Task A_file_in_the_old_Windows_code_page_is_read_as_text()
    {
        var church = await NewChurchAsync();
        var bytes = Encoding.Latin1.GetBytes("Person ID,First Name,Last Name,Status\r\nP1,Zo\u00e9,Quillfeather,Member\r\n");
        var preview = await AdminSession(church).PreviewAsync(bytes);
        Assert.Equal("Zo\u00e9 Quillfeather", preview.NewPersons.Single().Name);
    }
}
