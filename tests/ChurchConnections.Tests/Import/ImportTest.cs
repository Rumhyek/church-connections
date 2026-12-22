using System.Text;
using ChurchConnections.Abstractions.Import;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using ChurchConnections.Tests.Access;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Import;

/// <summary>
/// The base for tests of the Import's Services. They hand the real Services an invented CSV file and a real database and
/// read back what came out. Every name, address, phone number and ID is made up.
/// </summary>
public abstract class ImportTest : AccessTest
{
    /// <summary>The header of the invented export. Its names are ones the starting mapping knows.</summary>
    protected const string Header = "Person ID,First Name,Last Name,Phone,Email,Household ID,Household,Address,Status";

    /// <summary>An invented export of four Persons in three Households.</summary>
    protected static readonly string[] FourPersons =
    [
        "P100,Ada,Quillfeather,555-0101,ada@example.org,H1,Quillfeather,1 Lantern Row,Member",
        "P101,Bram,Quillfeather,,,H1,Quillfeather,1 Lantern Row,Child",
        "P102,Cora,Thistledown,555-0102,,H2,Thistledown,2 Marrow Lane,Regular attender",
        "P103,Dov,Underhill,555-0103,,H3,Underhill,3 Fennel Court,Member",
    ];

    /// <summary>Makes the bytes of a CSV file from its header and rows, with Windows line endings.</summary>
    protected static byte[] Csv(string header, params string[] rows) => Encoding.UTF8.GetBytes(string.Join("\r\n", rows.Prepend(header)) + "\r\n");

    /// <summary>The Services of one Admin's session. The held file lives in the host, so one scope sees what it held.</summary>
    protected sealed class Session(IServiceProvider scope)
    {
        /// <summary>The Service scope itself, for asking for any other Service.</summary>
        public IServiceProvider Scope { get; } = scope;

        /// <summary>Uploads a file.</summary>
        public Task<ImportFileRead> ReadAsync(byte[] content, string fileName = "people-export.csv") =>
            Scope.GetRequiredService<IReadImportFileService>().ReadAsync(fileName, content);

        /// <summary>The request that leaves the mapping as the file read gave it, with the given changes and status choices.</summary>
        public static ImportRequest RequestFor(ImportFileRead read, IEnumerable<ImportStatusChoice>? statusChoices = null, params (string Column, ImportTarget Target)[] changes) =>
            new(read.PendingImportId!,
                read.Columns.Select(c => new ImportColumnChoice(c.Name, changes.Any(x => x.Column == c.Name) ? changes.First(x => x.Column == c.Name).Target : c.Target)).ToList(),
                statusChoices?.ToList() ?? []);

        /// <summary>Uploads and previews.</summary>
        public async Task<ImportPreview> PreviewAsync(byte[] content, IEnumerable<ImportStatusChoice>? statusChoices = null, params (string Column, ImportTarget Target)[] changes)
        {
            var read = await ReadAsync(content);
            return await Scope.GetRequiredService<IPreviewImportService>().PreviewAsync(RequestFor(read, statusChoices, changes));
        }

        /// <summary>Uploads and confirms.</summary>
        public async Task<PastImport> ConfirmAsync(byte[] content, IEnumerable<ImportStatusChoice>? statusChoices = null, params (string Column, ImportTarget Target)[] changes)
        {
            var read = await ReadAsync(content);
            return await Scope.GetRequiredService<IConfirmImportService>().ConfirmAsync(RequestFor(read, statusChoices, changes));
        }
    }

    /// <summary>Starts a session as the church's Admin.</summary>
    protected Session AdminSession(TestChurch church) => new(AsAdmin(church));

    /// <summary>Reads every Person of the church, deleted or not, with their Household and Membership status.</summary>
    protected static async Task<List<Person>> PersonsAsync(TestChurch church)
    {
        await using var context = church.Context();
        return await context.Persons.IncludingDeleted().Include(p => p.Household).Include(p => p.MembershipStatus).OrderBy(p => p.SourcePersonId).ToListAsync();
    }

    /// <summary>Finds a Person by the Source system's person ID.</summary>
    protected static async Task<Person> PersonAsync(TestChurch church, string sourcePersonId) =>
        (await PersonsAsync(church)).Single(p => p.SourcePersonId == sourcePersonId);

    /// <summary>Makes a church and brings in <see cref="FourPersons"/>.</summary>
    protected async Task<(TestChurch Church, Session Admin)> ChurchWithFourPersonsAsync()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        await admin.ConfirmAsync(Csv(Header, FourPersons));
        return (church, admin);
    }

    /// <summary>Makes scopes for a Viewer, a custom Role holding everything but Change Settings, and a Team's Coordinator who is not an Admin.</summary>
    protected async Task<IReadOnlyList<(string Who, IServiceProvider Scope)>> NotAdminsAsync(TestChurch church)
    {
        var viewer = await AddLoginAsync(church, "viewer.import@example.org");
        var customRole = await AddCustomRoleAsync(church, "Everything but Settings", Permission.SeeCareLists, Permission.SeeTimelines, Permission.SeeInsights);
        var custom = await AddLoginAsync(church, "custom.import@example.org", roleId: customRole);
        var coordinator = await church.AddPersonAsync("Cory", "Coordinator");
        await church.AddTeamAsync("Coordinated Team", TeamType.Committee, coordinator);
        var coordinating = await AddLoginAsync(church, "coordinator.import@example.org", personId: coordinator);
        return
        [
            ("Viewer", As(church.Id, viewer)),
            ("custom Role", As(church.Id, custom)),
            ("Team's Coordinator", As(church.Id, coordinating)),
        ];
    }
}
