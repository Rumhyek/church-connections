using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Settings;

/// <summary>Saving one Fine tuning entry through <see cref="ISaveFineTuningService"/>: limits, one entry at a time, audit.</summary>
public class SaveFineTuningTests : FineTuningTest
{
    public static TheoryData<string, int[], int[]> Limits => new()
    {
        { FineTuningKeys.SmallSet, [2], [6] },
        { FineTuningKeys.CircumstanceReview, [0], [60] },
        { FineTuningKeys.InsightsMinimum, [5], [200] },
        { FineTuningKeys.InsightsLate, [10], [200] },
        { FineTuningKeys.DueSoon, [5, 0, 7], [50, 14, 90] },
    };

    [Theory]
    [MemberData(nameof(Limits))]
    public async Task An_entry_saves_at_its_lowest_and_highest_limit(string key, int[] lowest, int[] highest)
    {
        var church = await NewChurchAsync();

        var low = await SaveAsync(church, key, lowest);
        Assert.Empty(low.Problems);
        Assert.Equal(lowest, (await EntryAsync(church, key)).Numbers.Select(n => n.Current));

        var high = await SaveAsync(church, key, highest);
        Assert.Empty(high.Problems);
        Assert.Equal(highest, (await EntryAsync(church, key)).Numbers.Select(n => n.Current));
    }

    [Theory]
    [InlineData(FineTuningKeys.SmallSet, 1, "A small set must be from 2 to 6 Caregivers.")]
    [InlineData(FineTuningKeys.SmallSet, 7, "A small set must be from 2 to 6 Caregivers.")]
    [InlineData(FineTuningKeys.CircumstanceReview, -1, "The review lead must be from 0 to 60 days.")]
    [InlineData(FineTuningKeys.CircumstanceReview, 61, "The review lead must be from 0 to 60 days.")]
    [InlineData(FineTuningKeys.InsightsMinimum, 4, "The Insights minimum must be from 5 to 200 Connections.")]
    [InlineData(FineTuningKeys.InsightsMinimum, 201, "The Insights minimum must be from 5 to 200 Connections.")]
    [InlineData(FineTuningKeys.InsightsLate, 0, "The little late share must be from 10% to 200%, in steps of 10.")]
    [InlineData(FineTuningKeys.InsightsLate, 55, "The little late share must be from 10% to 200%, in steps of 10.")]
    [InlineData(FineTuningKeys.InsightsLate, 210, "The little late share must be from 10% to 200%, in steps of 10.")]
    public async Task A_number_outside_its_limit_is_refused_with_the_range_and_never_adjusted(string key, int number, string message)
    {
        var church = await NewChurchAsync();
        var before = await EntryAsync(church, key);

        var result = await SaveAsync(church, key, number);

        Assert.Null(result.Entry);
        Assert.Equal(message, Assert.Single(result.Problems));
        Assert.Equal(before.Numbers.Select(n => n.Current), (await EntryAsync(church, key)).Numbers.Select(n => n.Current));
    }

    [Theory]
    [InlineData(4, 2, 30, "The share of the Interval must be from 5% to 50%, in steps of 5.")]
    [InlineData(55, 2, 30, "The share of the Interval must be from 5% to 50%, in steps of 5.")]
    [InlineData(27, 2, 30, "The share of the Interval must be from 5% to 50%, in steps of 5.")]
    [InlineData(25, -1, 30, "The fewest days must be from 0 to 14 days.")]
    [InlineData(25, 15, 30, "The fewest days must be from 0 to 14 days.")]
    [InlineData(25, 2, 6, "The most days must be from 7 to 90 days.")]
    [InlineData(25, 2, 91, "The most days must be from 7 to 90 days.")]
    public async Task A_Due_soon_number_outside_its_limit_is_refused_naming_its_range(int share, int fewest, int most, string message)
    {
        var church = await NewChurchAsync();

        var result = await SaveAsync(church, FineTuningKeys.DueSoon, share, fewest, most);

        Assert.Equal(message, Assert.Single(result.Problems));
        Assert.False((await EntryAsync(church, FineTuningKeys.DueSoon)).IsChanged);
    }

    [Fact]
    public async Task Each_of_the_three_Due_soon_numbers_can_be_changed()
    {
        var church = await NewChurchAsync();

        await SaveAsync(church, FineTuningKeys.DueSoon, 30, 2, 30);
        Assert.Equal([30, 2, 30], (await EntryAsync(church, FineTuningKeys.DueSoon)).Numbers.Select(n => n.Current));
        await SaveAsync(church, FineTuningKeys.DueSoon, 30, 4, 30);
        Assert.Equal([30, 4, 30], (await EntryAsync(church, FineTuningKeys.DueSoon)).Numbers.Select(n => n.Current));
        await SaveAsync(church, FineTuningKeys.DueSoon, 30, 4, 45);
        Assert.Equal([30, 4, 45], (await EntryAsync(church, FineTuningKeys.DueSoon)).Numbers.Select(n => n.Current));
    }

    [Fact]
    public async Task Due_soon_is_refused_when_the_fewest_days_exceed_the_most_and_saved_when_they_are_equal()
    {
        var church = await NewChurchAsync();

        // The limits keep the most at 7 or more, so the fewest can exceed it only by reaching 8 to 14.
        var refused = await SaveAsync(church, FineTuningKeys.DueSoon, 25, 10, 7);
        Assert.Equal("The fewest days cannot be more than the most days.", Assert.Single(refused.Problems));
        Assert.False((await EntryAsync(church, FineTuningKeys.DueSoon)).IsChanged);

        var equal = await SaveAsync(church, FineTuningKeys.DueSoon, 25, 10, 10);
        Assert.Empty(equal.Problems);
        Assert.Equal([25, 10, 10], (await EntryAsync(church, FineTuningKeys.DueSoon)).Numbers.Select(n => n.Current));
    }

    [Fact]
    public async Task The_wrong_number_of_numbers_is_refused()
    {
        var church = await NewChurchAsync();

        var result = await SaveAsync(church, FineTuningKeys.DueSoon, 25);

        Assert.Single(result.Problems);
        Assert.Null(result.Entry);
    }

    [Fact]
    public async Task An_unknown_key_is_refused()
    {
        var church = await NewChurchAsync();

        var result = await SaveAsync(church, "no-such-value", 3);

        Assert.Single(result.Problems);
    }

    [Fact]
    public async Task The_Continuity_window_refuses_any_number_but_3_and_a_save_of_3_changes_nothing()
    {
        var church = await NewChurchAsync();

        var refused = await SaveAsync(church, FineTuningKeys.ContinuityWindow, 4);
        Assert.Equal("The Continuity window is fixed at 3 for now.", Assert.Single(refused.Problems));

        var same = await SaveAsync(church, FineTuningKeys.ContinuityWindow, 3);
        Assert.Equal("The Continuity window is fixed at 3 for now.", Assert.Single(same.Problems));
        Assert.Equal([3], (await EntryAsync(church, FineTuningKeys.ContinuityWindow)).Numbers.Select(n => n.Current));
    }

    [Fact]
    public async Task Saving_one_entry_leaves_the_other_five_as_they_were()
    {
        var church = await NewChurchAsync();
        await SaveAsync(church, FineTuningKeys.InsightsMinimum, 30);
        var before = await EntriesAsync(church);

        await SaveAsync(church, FineTuningKeys.SmallSet, 5);

        var after = await EntriesAsync(church);
        foreach (var (was, now) in before.Zip(after).Where(pair => pair.First.Key != FineTuningKeys.SmallSet))
        {
            Assert.Equal(was.Numbers.Select(n => n.Current), now.Numbers.Select(n => n.Current));
            Assert.Equal(was.IsChanged, now.IsChanged);
        }
    }

    [Fact]
    public async Task Saving_the_default_again_returns_the_entry_as_not_changed()
    {
        var church = await NewChurchAsync();
        await SaveAsync(church, FineTuningKeys.SmallSet, 5);

        var result = await SaveAsync(church, FineTuningKeys.SmallSet, 3);

        Assert.False(result.Entry!.IsChanged);
        Assert.False((await EntryAsync(church, FineTuningKeys.SmallSet)).IsChanged);
    }

    [Fact]
    public async Task A_save_returns_the_entry_as_saved()
    {
        var church = await NewChurchAsync();

        var result = await SaveAsync(church, FineTuningKeys.SmallSet, 5);

        Assert.Equal("A small set is at most 5 Caregivers.", result.Entry!.Sentence);
        Assert.Empty(result.Problems);
    }

    [Fact]
    public async Task A_save_is_audited_with_the_value_before_and_after_and_who_made_it()
    {
        var church = await NewChurchAsync();

        await SaveAsync(church, FineTuningKeys.SmallSet, 5);

        await using var context = church.Context();
        var entry = await context.AuditEntries.SingleAsync(e => e.RecordType == nameof(Church) && e.RecordId == church.Id);
        Assert.Equal(AuditAction.Changed, entry.Action);
        Assert.Equal(church.AdminLoginId, entry.LoginId);
        Assert.Contains("3", entry.BeforeJson);
        Assert.Contains("SmallSetMostCaregivers", entry.BeforeJson);
        Assert.Contains("5", entry.AfterJson);
        Assert.DoesNotContain("DueSoon", entry.AfterJson);
    }
}
