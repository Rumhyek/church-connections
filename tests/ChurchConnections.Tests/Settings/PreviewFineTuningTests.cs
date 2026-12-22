using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using ChurchConnections.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Tests.Settings;

/// <summary>What a proposed Fine tuning change would read as and do today, through <see cref="IPreviewFineTuningChangeService"/>.</summary>
public class PreviewFineTuningTests : FineTuningTest
{
    [Fact]
    public async Task The_sentence_reads_as_it_would_with_the_proposed_numbers()
    {
        var church = await NewChurchAsync();

        var preview = await PreviewAsync(church, FineTuningKeys.DueSoon, 40, 3, 45);

        Assert.Equal("Due soon begins when 40% of the Interval remains, never less than 3 days and never more than 45.", preview.Sentence);
        Assert.Empty(preview.Problems);
    }

    [Fact]
    public async Task A_number_out_of_range_returns_a_problem_and_no_sentence_or_effect_line()
    {
        var church = await NewChurchAsync();

        var preview = await PreviewAsync(church, FineTuningKeys.DueSoon, 60, 2, 30);

        Assert.Equal("The share of the Interval must be from 5% to 50%, in steps of 5.", Assert.Single(preview.Problems));
        Assert.Null(preview.Sentence);
        Assert.Null(preview.EffectLine);
    }

    [Fact]
    public async Task More_Persons_Due_soon_are_counted_against_today()
    {
        var small = await SmallChurchAsync();
        await BackdateRulesAsync(small.Church);
        await VisitedAgoAsync(small.Church, small.Cora, 17);

        // Monthly home bound visit: 30 days, 13 left. A quarter is 8 days, so Current now; half is 15 days, so Due soon.
        var preview = await PreviewAsync(small.Church, FineTuningKeys.DueSoon, 50, 2, 30);

        Assert.Equal("With this, 1 more Person would show as Due soon today. This is worked out from today.", preview.EffectLine);
    }

    [Fact]
    public async Task Fewer_Persons_Due_soon_are_counted_against_today()
    {
        var small = await SmallChurchAsync();
        await BackdateRulesAsync(small.Church);
        await VisitedAgoAsync(small.Church, small.Cora, 24);
        await VisitedAgoAsync(small.Church, small.Eli, 25);

        // 6 and 5 days left: both inside the default 8-day window. A 5% share rounds to 2 days, the fewest.
        var preview = await PreviewAsync(small.Church, FineTuningKeys.DueSoon, 5, 2, 30);

        Assert.Equal("With this, 2 fewer Persons would show as Due soon today. This is worked out from today.", preview.EffectLine);
    }

    [Fact]
    public async Task A_Household_Rule_is_counted_in_Households_and_both_Units_are_named_when_both_change()
    {
        var small = await SmallChurchAsync();
        await BackdateRulesAsync(small.Church);
        await VisitedAgoAsync(small.Church, small.Cora, 17);
        await using (var context = small.Church.Context())
        {
            var reasonId = await context.Reasons.Where(r => r.Name == "Elder visit").Select(r => r.Id).SingleAsync();
            var kindId = await context.Kinds.Where(k => k.Name == "Visit").Select(k => k.Id).SingleAsync();
            var teamId = await context.Teams.Where(t => t.Name == "Elders").Select(t => t.Id).SingleAsync();
            context.Connections.Add(new Connection
            {
                Date = Today.AddDays(-320), CaregiverId = small.Alma, KindId = kindId, ReasonId = reasonId, TeamId = teamId,
                Outcome = Abstractions.LogConnection.Outcome.Completed, LoggedByLoginId = small.Church.AdminLoginId, LoggedAt = Clock.GetUtcNow(),
                Visitees = [new ConnectionVisitee { PersonId = small.Alma }],
            });
            await context.SaveChangesAsync();
        }

        // Yearly Elder visit: 45 days left against a most-days limit of 30, so only a higher limit makes it Due soon.
        var preview = await PreviewAsync(small.Church, FineTuningKeys.DueSoon, 50, 2, 90);

        Assert.Equal("With this, 1 more Person and 1 more Household would show as Due soon today. This is worked out from today.", preview.EffectLine);
    }

    [Fact]
    public async Task No_change_is_said_when_the_counts_are_equal()
    {
        var small = await SmallChurchAsync();

        var preview = await PreviewAsync(small.Church, FineTuningKeys.DueSoon, 30, 2, 30);

        Assert.Equal("No change today. This is worked out from today.", preview.EffectLine);
    }

    [Fact]
    public async Task The_Circumstance_line_gives_the_count_under_the_proposed_lead_against_the_count_now()
    {
        var small = await SmallChurchAsync();
        await AddReviewCircumstanceAsync(small.Church, small.Bram, "In hospital", reviewInDays: 3);
        await AddReviewCircumstanceAsync(small.Church, small.Dov, "In hospital", reviewInDays: 10);
        await AddReviewCircumstanceAsync(small.Church, small.Hal, "In hospital", reviewInDays: 40);

        var wider = await PreviewAsync(small.Church, FineTuningKeys.CircumstanceReview, 14);
        var same = await PreviewAsync(small.Church, FineTuningKeys.CircumstanceReview, 7);
        var none = await PreviewAsync(small.Church, FineTuningKeys.CircumstanceReview, 0);

        Assert.Equal("With this, 2 Circumstances would show as up for review today, against 1 now. This is worked out from today.", wider.EffectLine);
        Assert.Equal("No change today. This is worked out from today.", same.EffectLine);
        Assert.Equal("With this, 0 Circumstances would show as up for review today, against 1 now. This is worked out from today.", none.EffectLine);
    }

    [Fact]
    public async Task The_lead_of_zero_is_explained_in_the_sentence()
    {
        var church = await NewChurchAsync();

        var preview = await PreviewAsync(church, FineTuningKeys.CircumstanceReview, 0);

        Assert.Equal("A Circumstance shows as up for review on its review date.", preview.Sentence);
    }

    [Theory]
    [InlineData(FineTuningKeys.SmallSet, 4)]
    [InlineData(FineTuningKeys.InsightsMinimum, 10)]
    [InlineData(FineTuningKeys.InsightsLate, 100)]
    public async Task Entries_whose_effect_is_not_cheap_to_work_out_show_the_sentence_alone(string key, int number)
    {
        var church = await NewChurchAsync();

        var preview = await PreviewAsync(church, key, number);

        Assert.NotNull(preview.Sentence);
        Assert.Null(preview.EffectLine);
    }

    [Fact]
    public async Task Lowering_the_Insights_minimum_cautions_that_small_numbers_mislead_and_gives_the_default()
    {
        var church = await NewChurchAsync();

        var lowered = await PreviewAsync(church, FineTuningKeys.InsightsMinimum, 8);
        var raised = await PreviewAsync(church, FineTuningKeys.InsightsMinimum, 40);

        Assert.Equal("Small numbers mislead. The default is 20 Connections with Mood.", lowered.Caution);
        Assert.Null(raised.Caution);
    }

    [Fact]
    public async Task A_preview_saves_nothing()
    {
        var small = await SmallChurchAsync();

        await PreviewAsync(small.Church, FineTuningKeys.DueSoon, 50, 2, 90);
        await PreviewAsync(small.Church, FineTuningKeys.SmallSet, 6);

        Assert.All(await EntriesAsync(small.Church), e => Assert.False(e.IsChanged));
        await using var context = small.Church.Context();
        Assert.Empty(await context.AuditEntries.Where(e => e.RecordType == nameof(Church)).ToListAsync());
    }

    [Fact]
    public async Task The_effect_line_names_nobody()
    {
        var small = await SmallChurchAsync();
        await BackdateRulesAsync(small.Church);
        await VisitedAgoAsync(small.Church, small.Cora, 17);

        var preview = await PreviewAsync(small.Church, FineTuningKeys.DueSoon, 50, 2, 30);

        Assert.DoesNotContain("Cora", preview.EffectLine);
        Assert.DoesNotContain("Cobbury", preview.EffectLine);
    }

    private async Task VisitedAgoAsync(TestChurch church, int personId, int daysAgo)
    {
        var weCare = await church.TeamIdAsync("We Care Committee");
        await church.AddConnectionAsync(personId, weCare, Today.AddDays(-daysAgo), personId);
    }
}
