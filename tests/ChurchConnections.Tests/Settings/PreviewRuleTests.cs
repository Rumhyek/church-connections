using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Tests.Settings;

/// <summary>
/// What a change to a Rule would do, through <see cref="IPreviewRuleService"/>: whom it covers, who would become
/// Uncovered or covered, and the sentence. Nothing is saved.
/// </summary>
public class PreviewRuleTests : RulesTest
{
    [Fact]
    public async Task Narrowing_a_Rule_returns_the_Persons_no_other_Rule_covers_and_not_those_another_Rule_still_covers()
    {
        var small = await SmallChurchAsync();
        var homeBound = await DraftOfAsync(small.Church, "Monthly home bound visit");
        var membersOnly = homeBound with { MembershipStatusIds = await IdsAsync(small.Church, "status", "Member") };

        var preview = await AdminService<IPreviewRuleService>(small.Church).PreviewAsync(membersOnly);

        // Cora is a Regular attender and only this Rule covers her. Eli is a Member and his Household's Elder Rule still covers him.
        Assert.Equal(["Cora Cobbury"], preview.WouldBecomeUncovered);
        Assert.Equal(["Eli Elmstead"], preview.CoveredNames);
        Assert.Equal(1, preview.CoverCount);
        Assert.Equal(2, preview.SavedCoverCount);
        Assert.Contains("Cora Cobbury", preview.UncoveredAfter);
    }

    [Fact]
    public async Task Widening_a_Rule_returns_the_Persons_who_are_Uncovered_today_and_would_be_covered()
    {
        var small = await SmallChurchAsync();
        var homeBound = await DraftOfAsync(small.Church, "Monthly home bound visit");
        var everyone = homeBound with { CircumstanceTypeIds = [] };

        var preview = await AdminService<IPreviewRuleService>(small.Church).PreviewAsync(everyone);

        // Bram and Fay are Regular attenders with no Circumstance. Dov and Gus are Children, which the Rule does not cover.
        Assert.Equal(["Bram Bramford", "Fay Fenwick"], preview.WouldBecomeCovered);
        Assert.Empty(preview.WouldBecomeUncovered);
        Assert.Equal(["Dov Dunstead", "Gus Fenwick"], preview.UncoveredAfter);
    }

    [Fact]
    public async Task A_Rule_with_Circumstances_covers_only_Persons_with_one_and_with_none_ticked_everyone_with_the_statuses()
    {
        var small = await SmallChurchAsync();
        await AddCircumstanceAsync(small.Church, small.Bram, "In hospital");
        var homeBound = await DraftOfAsync(small.Church, "Monthly home bound visit");
        var preview = AdminService<IPreviewRuleService>(small.Church);

        var one = await preview.PreviewAsync(homeBound);
        var either = await preview.PreviewAsync(homeBound with { CircumstanceTypeIds = await IdsAsync(small.Church, "circumstance", "Home bound", "In hospital") });
        var none = await preview.PreviewAsync(homeBound with { CircumstanceTypeIds = [] });

        Assert.Equal(["Cora Cobbury", "Eli Elmstead"], one.CoveredNames);
        Assert.Equal(["Bram Bramford", "Cora Cobbury", "Eli Elmstead"], either.CoveredNames);
        // Alma, Bram, Cora, Eli and Fay are Members or Regular attenders.
        Assert.Equal(5, none.CoverCount);
    }

    [Fact]
    public async Task A_Household_Rule_counts_Households_reports_the_Persons_inside_and_covers_every_Person_in_them()
    {
        var small = await SmallChurchAsync();
        var elders = await DraftOfAsync(small.Church, "Yearly Elder visit");
        var attenderHouseholds = elders with { MembershipStatusIds = await IdsAsync(small.Church, "status", "Regular attender") };

        var preview = await AdminService<IPreviewRuleService>(small.Church).PreviewAsync(attenderHouseholds);

        // Bram's, Cora's and the Fenwick Households. The Fenwick Household has two Persons.
        Assert.Equal(3, preview.CoverCount);
        Assert.Equal(4, preview.PersonCount);
        Assert.Equal(["the Bramford household", "the Cobbury household", "the Fenwick household"], preview.CoveredNames);
        // Gus is a Child no Rule covers, but his Household is covered through Fay.
        Assert.Contains("Gus Fenwick", preview.WouldBecomeCovered);
        Assert.DoesNotContain("Gus Fenwick", preview.UncoveredAfter);
    }

    [Fact]
    public async Task A_draft_that_covers_nobody_has_a_count_of_zero()
    {
        var small = await SmallChurchAsync();
        var draft = await DraftOfAsync(small.Church, "Weekly hospital visit");

        var preview = await AdminService<IPreviewRuleService>(small.Church).PreviewAsync(draft);

        Assert.Equal(0, preview.CoverCount);
        Assert.Empty(preview.CoveredNames);
    }

    [Fact]
    public async Task A_Person_whose_Membership_status_is_not_active_is_never_Uncovered()
    {
        var small = await SmallChurchAsync();
        var draft = await DraftOfAsync(small.Church, "Weekly hospital visit");

        var preview = await AdminService<IPreviewRuleService>(small.Church).PreviewAsync(draft);

        Assert.DoesNotContain("Hal Hazelhurst", preview.UncoveredAfter);
        Assert.DoesNotContain("Hal Hazelhurst", preview.WouldBecomeUncovered);
    }

    [Fact]
    public async Task The_saved_count_is_returned_for_an_existing_Rule_and_absent_for_a_new_one()
    {
        var small = await SmallChurchAsync();
        var service = AdminService<IPreviewRuleService>(small.Church);
        var saved = await DraftOfAsync(small.Church, "Monthly home bound visit");
        var fresh = await AdminService<IGetRuleService>(small.Church).GetNewAsync();

        var existing = await service.PreviewAsync(saved with { CircumstanceTypeIds = [] });
        var added = await service.PreviewAsync(fresh with { Name = "A new one" });

        Assert.Equal(2, existing.SavedCoverCount);
        Assert.Equal(5, existing.CoverCount);
        Assert.Null(added.SavedCoverCount);
    }

    [Fact]
    public async Task A_new_Rule_covering_Uncovered_Persons_would_cover_them()
    {
        var small = await SmallChurchAsync();
        var fresh = await AdminService<IGetRuleService>(small.Church).GetNewAsync();

        var preview = await AdminService<IPreviewRuleService>(small.Church).PreviewAsync(fresh with { Name = "Everyone" });

        Assert.Equal(["Bram Bramford", "Fay Fenwick"], preview.WouldBecomeCovered);
    }

    [Fact]
    public async Task Previewing_saves_nothing()
    {
        var small = await SmallChurchAsync();
        var before = await AdminService<IGetRulesService>(small.Church).GetAsync();
        var draft = await DraftOfAsync(small.Church, "Monthly home bound visit");
        var fresh = await AdminService<IGetRuleService>(small.Church).GetNewAsync();

        await AdminService<IPreviewRuleService>(small.Church).PreviewAsync(draft with { CircumstanceTypeIds = [], IntervalDays = 7 });
        await AdminService<IPreviewRuleService>(small.Church).PreviewAsync(fresh with { Name = "Never saved" });

        var after = await AdminService<IGetRulesService>(small.Church).GetAsync();
        Assert.Equal(before.RuleCount, after.RuleCount);
        Assert.Equal(
            before.Teams.SelectMany(t => t.Rules).Select(r => (r.Id, r.Sentence.Text, r.CoverCount)),
            after.Teams.SelectMany(t => t.Rules).Select(r => (r.Id, r.Sentence.Text, r.CoverCount)));
    }

    [Fact]
    public async Task Problems_are_returned_for_a_missing_name_status_and_Kind()
    {
        var church = await NewChurchAsync();
        var fresh = await AdminService<IGetRuleService>(church).GetNewAsync();

        var preview = await AdminService<IPreviewRuleService>(church).PreviewAsync(fresh with { MembershipStatusIds = [], KindIds = [] });

        Assert.Equal(
            [
                "Give the Rule a short name.",
                "Choose at least one Membership status, under \u201cwho this Rule covers\u201d.",
                "Choose at least one Kind.",
            ],
            preview.Problems);
        Assert.Empty((await AdminService<IPreviewRuleService>(church).PreviewAsync(fresh with { Name = "Fine" })).Problems);
    }

    [Fact]
    public async Task Retiring_names_who_would_become_Uncovered_and_the_Team_the_Rule_stops_planning_for()
    {
        var small = await SmallChurchAsync();
        var ruleId = await small.Church.RuleIdAsync("Monthly home bound visit");

        var retire = await AdminService<IPreviewRuleService>(small.Church).PreviewRetireAsync(ruleId);

        Assert.NotNull(retire);
        Assert.Equal("Monthly home bound visit", retire.Name);
        Assert.Equal("We Care Committee", retire.TeamName);
        Assert.Equal(["Cora Cobbury"], retire.WouldBecomeUncovered); // Eli's Household is covered by the Elder Rule.
        Assert.Null(await AdminService<IPreviewRuleService>(small.Church).PreviewRetireAsync(999_999));
    }

    [Fact]
    public async Task The_sentence_reads_each_form_of_who_is_covered()
    {
        var church = await NewChurchAsync();
        var preview = AdminService<IPreviewRuleService>(church);
        var elders = await church.TeamIdAsync("Elders");
        RuleDraft Draft(Unit unit, string[] statuses, string[] circumstances, string[] kinds, string[] reasons, Continuity continuity = Continuity.Any, int interval = 30) =>
            new(null, "Test", elders, unit,
                IdsAsync(church, "status", statuses).Result, IdsAsync(church, "circumstance", circumstances).Result,
                IdsAsync(church, "kind", kinds).Result, IdsAsync(church, "reason", reasons).Result, continuity, interval);

        string Text(RuleDraft draft) => preview.PreviewAsync(draft).Result.Sentence.Text;

        Assert.Equal(
            "Every member Person should receive a visit from anyone in Elders every month.",
            Text(Draft(Unit.Person, ["Member"], [], ["Visit"], [])));
        Assert.Equal(
            "Every member or regular attender Person who is home bound should receive a visit or call from anyone in Elders every month.",
            Text(Draft(Unit.Person, ["Member", "Regular attender"], ["Home bound"], ["Visit", "Call"], [])));
        Assert.Equal(
            "Every member Person who is home bound or in hospital should receive a visit from anyone in Elders every month.",
            Text(Draft(Unit.Person, ["Member"], ["Home bound", "In hospital"], ["Visit"], [])));
        Assert.Equal(
            "Every member Person who is home bound or has a new baby should receive a visit from anyone in Elders every month.",
            Text(Draft(Unit.Person, ["Member"], ["Home bound", "New baby"], ["Visit"], [])));
        Assert.Equal(
            "Every member Person who is a new member should receive a visit from anyone in Elders every month.",
            Text(Draft(Unit.Person, ["Member"], ["New member"], ["Visit"], [])));
        Assert.Equal(
            "Every member Household with someone who is home bound should receive a visit from anyone in Elders every month.",
            Text(Draft(Unit.Household, ["Member"], ["Home bound"], ["Visit"], [])));
        Assert.Equal(
            "Every member Person should receive a visit, call or card from anyone in Elders every month.",
            Text(Draft(Unit.Person, ["Member"], [], ["Visit", "Call", "Card"], [])));
    }

    [Fact]
    public async Task The_sentence_chooses_a_or_an_and_words_each_Continuity_and_Interval()
    {
        var church = await NewChurchAsync();
        await using (var context = church.Context())
        {
            context.Kinds.Add(new ChurchConnections.Domain.Settings.Kind { Name = "Email", Picture = KindPicture.Envelope, Color = KindColor.Blue, SortOrder = 9 });
            await context.SaveChangesAsync();
        }

        var preview = AdminService<IPreviewRuleService>(church);
        var team = await church.TeamIdAsync("Pastor");
        var member = await IdsAsync(church, "status", "Member");
        var email = await IdsAsync(church, "kind", "Email");
        RuleDraft With(Continuity continuity, int days) => new(null, "T", team, Unit.Person, member, [], email, [], continuity, days);

        Assert.Equal("Every member Person should receive an email from the same Caregiver in Pastor every week.", (await preview.PreviewAsync(With(Continuity.SameCaregiver, 7))).Sentence.Text);
        Assert.Equal("Every member Person should receive an email from a small set of Caregivers in Pastor every two weeks.", (await preview.PreviewAsync(With(Continuity.SmallSet, 14))).Sentence.Text);
        Assert.Equal("Every member Person should receive an email from someone different each time in Pastor every two months.", (await preview.PreviewAsync(With(Continuity.Rotate, 61))).Sentence.Text);
        Assert.Equal("Every member Person should receive an email from anyone in Pastor every three months.", (await preview.PreviewAsync(With(Continuity.Any, 91))).Sentence.Text);
        Assert.Equal("Every member Person should receive an email from anyone in Pastor every six months.", (await preview.PreviewAsync(With(Continuity.Any, 182))).Sentence.Text);
        Assert.Equal("Every member Person should receive an email from anyone in Pastor every year.", (await preview.PreviewAsync(With(Continuity.Any, 365))).Sentence.Text);
    }

    [Fact]
    public async Task An_empty_part_reads_in_brackets_and_Reasons_are_optional()
    {
        var church = await NewChurchAsync();
        var preview = AdminService<IPreviewRuleService>(church);
        var fresh = await AdminService<IGetRuleService>(church).GetNewAsync();

        var empty = await preview.PreviewAsync(fresh with { MembershipStatusIds = [], KindIds = [], ReasonIds = [] });
        Assert.Equal("Every (no Membership status) Person should receive (no Kind) from anyone in Elders every month.", empty.Sentence.Text);
        Assert.Equal("It counts Connections of any Reason.", empty.Sentence.ReasonText);

        var two = await preview.PreviewAsync(fresh with { ReasonIds = await IdsAsync(church, "reason", "We Care", "Hospital") });
        Assert.Equal("It counts Connections whose Reason is We Care or Hospital.", two.Sentence.ReasonText);
        Assert.Equal("We Care or Hospital", two.Sentence.Reasons);
    }
}
