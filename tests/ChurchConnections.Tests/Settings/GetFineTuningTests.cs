using ChurchConnections.Abstractions.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>What the Fine tuning section reads, through <see cref="IGetFineTuningService"/> and the line of the section list.</summary>
public class GetFineTuningTests : FineTuningTest
{
    [Fact]
    public async Task A_new_church_has_the_six_entries_at_their_defaults_in_the_documented_words()
    {
        var church = await NewChurchAsync();

        var entries = await EntriesAsync(church);

        Assert.Equal(FineTuningKeys.All, entries.Select(e => e.Key));
        Assert.All(entries, e => Assert.False(e.IsChanged));
        Assert.Equal(
        [
            "Due soon begins when a quarter of the Interval remains, never less than 2 days and never more than 30.",
            "A small set is at most 3 Caregivers.",
            "A Circumstance shows as up for review 7 days before its review date.",
            "Insights shows a comparison only from 20 Connections with Mood.",
            "Insights counts a Connection as a little late when it is up to half an Interval late, and very late beyond that.",
            "Insights judges Continuity over a Person's last 3 completed Connections under the Rule: one Caregiver is same Caregiver, two or three with someone repeating is small set, all different is rotating.",
        ], entries.Select(e => e.Sentence));
        Assert.Equal(entries.Select(e => e.Sentence), entries.Select(e => e.DefaultSentence));
    }

    [Fact]
    public async Task Each_entry_carries_its_numbers_defaults_and_limits()
    {
        var church = await NewChurchAsync();

        var dueSoon = await EntryAsync(church, FineTuningKeys.DueSoon);

        Assert.Equal([25, 2, 30], dueSoon.Numbers.Select(n => n.Current));
        Assert.Equal([25, 2, 30], dueSoon.Numbers.Select(n => n.Default));
        Assert.Equal([(5, 50, 5), (0, 14, 1), (7, 90, 1)], dueSoon.Numbers.Select(n => (n.Lowest, n.Highest, n.Step)));
        Assert.Equal("5% to 50%, in steps of 5", dueSoon.Numbers[0].RangeText);
        Assert.Equal("0 to 14 days", dueSoon.Numbers[1].RangeText);
        Assert.True(dueSoon.CanEdit);
    }

    [Fact]
    public async Task Each_entry_says_where_it_shows()
    {
        var church = await NewChurchAsync();

        var entries = await EntriesAsync(church);

        Assert.Equal("Affects the Care list, My visits, Home and the Care sheet.", entries[0].Affects);
        Assert.Equal("Affects Suggestions under a Rule that asks for a small set.", entries[1].Affects);
        Assert.Equal("Affects Home and the Person page.", entries[2].Affects);
        Assert.All(entries.Skip(3), e => Assert.Equal("Affects Insights.", e.Affects));
    }

    [Fact]
    public async Task The_Continuity_window_is_shown_but_cannot_be_edited_and_says_it_is_fixed()
    {
        var church = await NewChurchAsync();

        var window = await EntryAsync(church, FineTuningKeys.ContinuityWindow);

        Assert.False(window.CanEdit);
        Assert.Equal([3], window.Numbers.Select(n => n.Current));
        Assert.Equal("Fixed at 3 for now.", window.Note);
    }

    [Fact]
    public async Task A_saved_entry_carries_the_new_number_uses_it_in_its_sentence_and_is_marked_changed()
    {
        var church = await NewChurchAsync();

        await SaveAsync(church, FineTuningKeys.SmallSet, 4);

        var entry = await EntryAsync(church, FineTuningKeys.SmallSet);
        Assert.Equal([4], entry.Numbers.Select(n => n.Current));
        Assert.Equal("A small set is at most 4 Caregivers.", entry.Sentence);
        Assert.Equal("A small set is at most 3 Caregivers.", entry.DefaultSentence);
        Assert.True(entry.IsChanged);
    }

    [Fact]
    public async Task Sentences_say_percent_when_the_share_is_not_a_quarter_or_a_half()
    {
        var church = await NewChurchAsync();

        await SaveAsync(church, FineTuningKeys.DueSoon, 40, 1, 45);
        await SaveAsync(church, FineTuningKeys.InsightsLate, 80);
        await SaveAsync(church, FineTuningKeys.CircumstanceReview, 0);

        var entries = await EntriesAsync(church);
        Assert.Equal("Due soon begins when 40% of the Interval remains, never less than 1 day and never more than 45.", entries[0].Sentence);
        Assert.Equal("A Circumstance shows as up for review on its review date.", entries[2].Sentence);
        Assert.Equal("Insights counts a Connection as a little late when it is up to 80% of an Interval late, and very late beyond that.", entries[4].Sentence);
    }

    [Fact]
    public async Task Another_churchs_values_are_never_returned()
    {
        var first = await NewChurchAsync();
        var second = await NewChurchAsync();

        await SaveAsync(first, FineTuningKeys.SmallSet, 5);

        Assert.Equal([3], (await EntryAsync(second, FineTuningKeys.SmallSet)).Numbers.Select(n => n.Current));
        Assert.False((await EntryAsync(second, FineTuningKeys.SmallSet)).IsChanged);
    }

    [Fact]
    public async Task The_section_list_says_all_at_their_defaults_or_how_many_changed()
    {
        var church = await NewChurchAsync();
        async Task<string?> Line() => (await AdminService<IGetSettingsSummaryService>(church).GetAsync())
            .Single(s => s.Section == SettingsSection.FineTuning).Text;
        Assert.Equal("All at their defaults", await Line());

        await SaveAsync(church, FineTuningKeys.SmallSet, 4);
        Assert.Equal("1 changed from the default", await Line());

        await SaveAsync(church, FineTuningKeys.DueSoon, 30, 2, 30);
        Assert.Equal("2 changed from the default", await Line());

        await SaveAsync(church, FineTuningKeys.SmallSet, 3);
        Assert.Equal("1 changed from the default", await Line());
    }

    [Fact]
    public async Task The_summary_line_is_never_a_warning()
    {
        var church = await NewChurchAsync();
        await SaveAsync(church, FineTuningKeys.SmallSet, 4);

        var line = (await AdminService<IGetSettingsSummaryService>(church).GetAsync()).Single(s => s.Section == SettingsSection.FineTuning);

        Assert.False(line.IsWarning);
    }
}
