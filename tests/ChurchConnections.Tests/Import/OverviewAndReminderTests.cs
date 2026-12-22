using ChurchConnections.Abstractions.Import;
using ChurchConnections.Abstractions.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Import;

/// <summary>The section's standing state, the reminder and the status Home reads.</summary>
public class OverviewAndReminderTests : ImportTest
{
    [Fact]
    public async Task With_no_Import_yet_the_overview_says_so_and_the_default_reminder_is_a_month()
    {
        var church = await NewChurchAsync();
        var overview = await AdminSession(church).Scope.GetRequiredService<IGetImportOverviewService>().GetAsync();

        Assert.Equal("ShelbyNext Membership", overview.SourceSystemName);
        Assert.Null(overview.LastImportOn);
        Assert.Null(overview.DaysSinceLastImport);
        Assert.Equal(30, overview.ReminderDays);
        Assert.True(overview.IsReminderDue);
        Assert.Empty(overview.PastImports);
    }

    [Fact]
    public async Task The_reminder_is_due_only_when_the_last_Import_is_older_than_the_age_and_past_Imports_come_newest_first()
    {
        var (_, admin) = await ChurchWithFourPersonsAsync();
        var overviewService = admin.Scope.GetRequiredService<IGetImportOverviewService>();

        Clock.Advance(TimeSpan.FromDays(10));
        await admin.ConfirmAsync(Csv(Header, FourPersons.Take(3).ToArray()));
        Clock.Advance(TimeSpan.FromDays(30));
        var thirtyDays = await overviewService.GetAsync();
        Assert.Equal((30, false, 1), (thirtyDays.DaysSinceLastImport, thirtyDays.IsReminderDue, thirtyDays.DaysUntilNextReminder));

        Clock.Advance(TimeSpan.FromDays(1));
        var thirtyOne = await overviewService.GetAsync();
        Assert.Equal((31, true, null), (thirtyOne.DaysSinceLastImport, thirtyOne.IsReminderDue, thirtyOne.DaysUntilNextReminder));

        Assert.Equal([1, 0], thirtyOne.PastImports.Select(p => p.NoLongerPresentCount));
        Assert.Equal([0, 4], thirtyOne.PastImports.Select(p => p.NewCount));
        Assert.Equal(new DateOnly(2026, 12, 30), thirtyOne.LastImportOn);
        Assert.True(thirtyOne.PastImports[0].On > thirtyOne.PastImports[1].On);
    }

    [Fact]
    public async Task Setting_the_reminder_age_changes_when_it_is_due_and_a_value_outside_the_range_is_refused()
    {
        var (_, admin) = await ChurchWithFourPersonsAsync();
        var set = admin.Scope.GetRequiredService<ISetImportReminderAgeService>();
        Clock.Advance(TimeSpan.FromDays(20));

        await set.SetAsync(14);
        var overview = await admin.Scope.GetRequiredService<IGetImportOverviewService>().GetAsync();
        Assert.Equal((14, true), (overview.ReminderDays, overview.IsReminderDue));

        await set.SetAsync(365);
        Assert.False((await admin.Scope.GetRequiredService<IGetImportOverviewService>().GetAsync()).IsReminderDue);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => set.SetAsync(6));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => set.SetAsync(366));
        Assert.Equal(365, (await admin.Scope.GetRequiredService<IGetImportOverviewService>().GetAsync()).ReminderDays);
    }

    [Fact]
    public async Task The_section_line_in_the_Settings_list_says_how_long_ago_and_warns_in_words_when_past()
    {
        var church = await NewChurchAsync();
        var admin = AdminSession(church);
        var summary = admin.Scope.GetRequiredService<IGetSettingsSummaryService>();
        SettingsSectionSummary Import(IReadOnlyList<SettingsSectionSummary> all) => all.Single(s => s.Section == SettingsSection.Import);

        Assert.Equal(new SettingsSectionSummary(SettingsSection.Import, "No Import yet", true), Import(await summary.GetAsync()));

        await admin.ConfirmAsync(Csv(Header, FourPersons));
        Assert.Equal(new SettingsSectionSummary(SettingsSection.Import, "Last one today", false), Import(await summary.GetAsync()));

        Clock.Advance(TimeSpan.FromDays(12));
        Assert.Equal("Last one 12 days ago", Import(await summary.GetAsync()).Text);

        Clock.Advance(TimeSpan.FromDays(67));
        Assert.Equal(new SettingsSectionSummary(SettingsSection.Import, "Last one 79 days ago, past the 30-day reminder", true), Import(await summary.GetAsync()));
    }

    [Fact]
    public async Task The_status_gives_an_Admin_the_age_and_the_flagged_count_and_anyone_else_nothing()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        await admin.ConfirmAsync(Csv(Header, FourPersons.Take(2).ToArray()));
        Clock.Advance(TimeSpan.FromDays(40));

        var status = await admin.Scope.GetRequiredService<IGetImportStatusService>().GetAsync();
        Assert.Equal(new ImportStatus(40, 30, true, 2), status);

        foreach (var (who, scope) in await NotAdminsAsync(church))
        {
            Assert.True(await scope.GetRequiredService<IGetImportStatusService>().GetAsync() is null, $"{who} was given the Import status.");
        }
    }

    [Fact]
    public async Task Every_Import_Service_refuses_a_Viewer_a_custom_Role_and_a_Coordinator()
    {
        var (church, admin) = await ChurchWithFourPersonsAsync();
        var read = await admin.ReadAsync(Csv(Header, FourPersons));
        var request = Session.RequestFor(read);

        foreach (var (who, scope) in await NotAdminsAsync(church))
        {
            var calls = new Dictionary<string, Func<Task>>
            {
                ["overview"] = () => scope.GetRequiredService<IGetImportOverviewService>().GetAsync(),
                ["read"] = () => scope.GetRequiredService<IReadImportFileService>().ReadAsync("people.csv", Csv(Header, FourPersons)),
                ["preview"] = () => scope.GetRequiredService<IPreviewImportService>().PreviewAsync(request),
                ["confirm"] = () => scope.GetRequiredService<IConfirmImportService>().ConfirmAsync(request),
                ["abandon"] = () => scope.GetRequiredService<IAbandonImportService>().AbandonAsync(request.PendingImportId),
                ["reminder"] = () => scope.GetRequiredService<ISetImportReminderAgeService>().SetAsync(14),
            };

            foreach (var (name, call) in calls)
            {
                var refusal = await Record.ExceptionAsync(call);
                Assert.True(refusal is NotPermittedException, $"{who} calling {name} was not refused.");
            }
        }

        // Nothing changed: the file is still held for the Admin, and the reminder age is as it was.
        Assert.NotNull(await admin.Scope.GetRequiredService<IPreviewImportService>().PreviewAsync(request));
        Assert.Equal(30, (await admin.Scope.GetRequiredService<IGetImportOverviewService>().GetAsync()).ReminderDays);
    }

    [Fact]
    public async Task Another_church_sees_none_of_this_churchs_Imports_or_Persons()
    {
        var (_, admin) = await ChurchWithFourPersonsAsync();
        var other = await NewChurchAsync("Another Invented Church");
        var otherAdmin = AdminSession(other);

        var overview = await otherAdmin.Scope.GetRequiredService<IGetImportOverviewService>().GetAsync();
        Assert.Empty(overview.PastImports);

        // The same file into the other church is a first Import there: everyone is new, nobody is missing.
        var preview = await otherAdmin.PreviewAsync(Csv(Header, FourPersons));
        Assert.Equal(4, preview.NewPersons.Count);
        _ = admin;
    }
}
