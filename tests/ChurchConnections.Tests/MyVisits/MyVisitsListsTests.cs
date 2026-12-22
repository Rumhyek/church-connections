using ChurchConnections.Abstractions.CareList;
using Microsoft.Extensions.DependencyInjection;
using ChurchConnections.Abstractions.Settings;

namespace ChurchConnections.Tests.MyVisits;

/// <summary>Whose list a row is on, how each list is ranked and counted, and who may read which list.</summary>
public class MyVisitsListsTests : MyVisitsTest
{
    [Fact]
    public async Task A_Caregiver_gets_their_own_Standing_assignments_as_the_main_list_and_every_other_Caregiver_in_Team_order()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        var (quills, _) = await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        var (marlowes, _) = await AddHouseholdAsync(scene.Church, "Marlowe", "Jo", "Kit");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, quills);
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, marlowes);

        var visits = await GetAsync(scene, scene.BenLogin);

        Assert.Equal(scene.Ben, visits.Main!.CaregiverId);
        Assert.True(visits.MainIsSignedInUser);
        Assert.Equal(["The Quill household"], visits.Main.Rows.Select(r => r.Subject.Name).ToArray());
        Assert.Equal([scene.Ada, scene.Cara], visits.Others.Select(o => o.CaregiverId).ToArray());
        Assert.Equal(["Ada Wrenfield", "Cara Zellmoor"], visits.Others.Select(o => o.CaregiverName).ToArray());
        Assert.Equal(["The Marlowe household"], visits.Others[1].Rows.Select(r => r.Subject.Name).ToArray());
        Assert.Equal("Test Elders", visits.TeamName);
    }

    [Fact]
    public async Task A_user_who_is_not_a_Caregiver_on_the_Team_gets_no_main_list_and_every_Caregiver_as_the_others()
    {
        var scene = await SceneAsync();

        foreach (var login in new[] { scene.OutsiderLogin, scene.OtherCoordinatorLogin, scene.Church.AdminLoginId })
        {
            var visits = await GetAsync(scene, login);

            Assert.Null(visits.Main);
            Assert.False(visits.MainIsSignedInUser);
            Assert.Equal([scene.Ada, scene.Ben, scene.Cara], visits.Others.Select(o => o.CaregiverId).ToArray());
        }
    }

    [Fact]
    public async Task The_Teams_Coordinator_or_an_Admin_asking_for_a_named_Caregiver_gets_theirs_as_the_main_list_marked_as_not_their_own()
    {
        var scene = await SceneAsync();

        foreach (var login in new[] { scene.AdaLogin, scene.Church.AdminLoginId })
        {
            var visits = await GetAsync(scene, login, caregiver: scene.Cara);

            Assert.Equal(scene.Cara, visits.Main!.CaregiverId);
            Assert.False(visits.MainIsSignedInUser);
            Assert.DoesNotContain(visits.Others, o => o.CaregiverId == scene.Cara);
            Assert.Equal(2, visits.Others.Count);
        }
    }

    [Fact]
    public async Task Anyone_else_asking_for_a_named_Caregiver_gets_the_ordinary_page()
    {
        var scene = await SceneAsync();

        var caregiver = await GetAsync(scene, scene.BenLogin, caregiver: scene.Cara);
        var viewer = await GetAsync(scene, scene.OutsiderLogin, caregiver: scene.Cara);
        var otherCoordinator = await GetAsync(scene, scene.OtherCoordinatorLogin, caregiver: scene.Cara);

        Assert.Equal(scene.Ben, caregiver.Main!.CaregiverId);
        Assert.True(caregiver.MainIsSignedInUser);
        Assert.Null(viewer.Main);
        Assert.Null(otherCoordinator.Main);
    }

    [Fact]
    public async Task A_named_Caregiver_who_is_not_on_the_Team_is_ignored()
    {
        var scene = await SceneAsync();
        var stranger = await scene.Church.AddPersonAsync("Sol", "Nowhere", status: "Inactive");

        var visits = await GetAsync(scene, scene.AdaLogin, caregiver: stranger);

        Assert.Equal(scene.Ada, visits.Main!.CaregiverId);
        Assert.True(visits.MainIsSignedInUser);
        Assert.Equal(2, visits.Others.Count);
    }

    [Fact]
    public async Task An_open_Need_of_the_Team_is_first_on_the_list_of_the_Caregiver_holding_that_Persons_Household_and_on_no_other_list()
    {
        var scene = await SceneAsync();
        var rule = await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        var (quills, quillPeople) = await AddHouseholdAsync(scene.Church, "Quill", "Pat", "Sue");
        var (marlowes, _) = await AddHouseholdAsync(scene.Church, "Marlowe", "Jo");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, quills);
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, marlowes);
        var need = await AddNeedAsync(scene.Church, quillPeople[1], scene.Team, "Needs a lift to church");
        await AddNeedAsync(scene.Church, quillPeople[0], scene.OtherTeam, "Another Team's Need");

        var visits = await GetAsync(scene, scene.BenLogin);

        var first = visits.Main!.Rows[0];
        Assert.Equal($"need:{need}", first.Key);
        Assert.Equal("Needs a lift to church", first.Need!.Text);
        Assert.Equal("Sue Quill", first.Subject.Name);
        Assert.Equal(1, visits.Main.Counts.Needs);
        Assert.Equal(3, visits.Main.Rows.Count);
        Assert.Contains(visits.Main.Rows, r => r.Key == $"rule:{rule}:household:{quills}");
        Assert.DoesNotContain(visits.Others.SelectMany(o => o.Rows), r => r.IsNeed);
    }

    [Fact]
    public async Task A_Household_with_no_Standing_assignment_is_under_no_Caregiver_yet_and_on_nobodys_list_and_so_is_its_Need()
    {
        var scene = await SceneAsync();
        var rule = await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        var (quills, quillPeople) = await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        var need = await AddNeedAsync(scene.Church, quillPeople[0], scene.Team, "Wants a call");

        var visits = await GetAsync(scene, scene.BenLogin);

        Assert.Equal("No Caregiver yet", visits.NoCaregiver!.CaregiverName);
        Assert.Null(visits.NoCaregiver.CaregiverId);
        Assert.Equal([$"need:{need}", $"rule:{rule}:household:{quills}"], visits.NoCaregiver.Rows.Select(r => r.Key).ToArray());
        Assert.Empty(visits.Main!.Rows);
        Assert.All(visits.Others, o => Assert.Empty(o.Rows));
    }

    [Fact]
    public async Task There_is_no_no_Caregiver_yet_entry_when_every_row_is_held()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        var (quills, _) = await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ada, quills);

        Assert.Null((await GetAsync(scene, scene.BenLogin)).NoCaregiver);
    }

    [Fact]
    public async Task Counts_match_the_rows_of_the_main_list_and_of_each_other_Caregiver()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Monthly visit", scene.Team, Unit.Household, 100);
        var (overdue, overduePeople) = await AddHouseholdAsync(scene.Church, "Overdue", "Ona");
        var (soon, soonPeople) = await AddHouseholdAsync(scene.Church, "Soon", "Sal");
        var (current, currentPeople) = await AddHouseholdAsync(scene.Church, "Current", "Cy");
        var (other, _) = await AddHouseholdAsync(scene.Church, "Other", "Oz");
        foreach (var household in new[] { overdue, soon, current })
        {
            await AddStandingAsync(scene.Church, scene.Team, scene.Ben, household);
        }

        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, other);
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-150), overduePeople);
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-90), soonPeople);
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-10), currentPeople);
        await AddNeedAsync(scene.Church, currentPeople[0], scene.Team, "A request");

        var visits = await GetAsync(scene, scene.BenLogin);

        var main = visits.Main!;
        Assert.Equal(new MyVisitsCountsShape(1, 1, 1, 1), Shape(main));
        Assert.Equal(4, main.Rows.Count);
        Assert.Equal(new MyVisitsCountsShape(0, 1, 0, 0), Shape(visits.Others.Single(o => o.CaregiverId == scene.Cara)));
        Assert.Equal(new MyVisitsCountsShape(0, 0, 0, 0), Shape(visits.Others.Single(o => o.CaregiverId == scene.Ada)));
    }

    private sealed record MyVisitsCountsShape(int Needs, int Overdue, int DueSoon, int Current);

    private static MyVisitsCountsShape Shape(Abstractions.MyVisits.MyVisitsList list) =>
        new(list.Counts.Needs, list.Counts.Overdue, list.Counts.DueSoon, list.Counts.Current);

    [Fact]
    public async Task The_rank_is_Need_then_Overdue_by_Lateness_then_Due_soon_then_Current_by_soonest_due()
    {
        var scene = await SceneAsync();
        var rule = await AddRuleAsync(scene.Church, "Monthly visit", scene.Team, Unit.Household, 100);
        var houses = new List<(int Household, int[] People)>();
        foreach (var name in new[] { "Aaa", "Bbb", "Ccc", "Ddd", "Eee" })
        {
            var house = await AddHouseholdAsync(scene.Church, name, name + "ie");
            await AddStandingAsync(scene.Church, scene.Team, scene.Ben, house.Household);
            houses.Add(house);
        }

        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-120), houses[0].People);  // 20 late
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-150), houses[1].People);  // 50 late
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-90), houses[2].People);   // due soon
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-10), houses[3].People);   // current, due in 90
        await scene.Church.AddConnectionAsync(scene.Ben, scene.Team, Today.AddDays(-40), houses[4].People);   // current, due in 60
        var need = await AddNeedAsync(scene.Church, houses[3].People[0], scene.Team, "A request");

        var keys = (await GetAsync(scene, scene.BenLogin)).Main!.Rows.Select(r => r.Key).ToArray();

        Assert.Equal(
            [$"need:{need}", $"rule:{rule}:household:{houses[1].Household}", $"rule:{rule}:household:{houses[0].Household}",
                $"rule:{rule}:household:{houses[2].Household}", $"rule:{rule}:household:{houses[4].Household}", $"rule:{rule}:household:{houses[3].Household}"],
            keys);
    }

    [Fact]
    public async Task A_Person_given_a_different_Caregiver_as_an_exception_is_on_that_Caregivers_list_and_not_double_counted_on_the_Households()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Person visit", scene.Team, Unit.Person, 90);
        var (marlowes, marlowe) = await AddHouseholdAsync(scene.Church, "Marlowe", "Jo", "Kit");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, marlowes);
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, personId: marlowe[1]);

        var visits = await GetAsync(scene, scene.BenLogin);

        Assert.Equal(["Jo Marlowe"], visits.Main!.Rows.Select(r => r.Subject.Name).ToArray());
        Assert.Equal(["Kit Marlowe"], visits.Others.Single(o => o.CaregiverId == scene.Cara).Rows.Select(r => r.Subject.Name).ToArray());
        Assert.Equal(2, visits.Main.Rows.Count + visits.Others.Sum(o => o.Rows.Count));
    }

    [Fact]
    public async Task A_Standing_Team_whose_Rules_are_not_same_Caregiver_still_returns_lists_by_Standing_assignment()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Rotating visit", scene.Team, Unit.Household, 90, Continuity.Rotate);
        var (quills, _) = await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        await AddStandingAsync(scene.Church, scene.Team, scene.Cara, quills);

        var visits = await GetAsync(scene, scene.CaraViewerLogin);

        Assert.Single(visits.Main!.Rows);
    }

    [Fact]
    public async Task The_page_says_how_many_Rules_the_Team_has_so_a_row_names_its_Rule_only_when_there_are_several()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        Assert.Equal(1, (await GetAsync(scene, scene.BenLogin)).RuleCount);

        await AddRuleAsync(scene.Church, "Quarterly visit", scene.Team, Unit.Household, 90);
        await AddRuleAsync(scene.Church, "Another Team's Rule", scene.OtherTeam, Unit.Household, 90);

        Assert.Equal(2, (await GetAsync(scene, scene.BenLogin)).RuleCount);
    }

    [Fact]
    public async Task A_Committee_Team_has_no_My_visits()
    {
        var scene = await SceneAsync();
        var committee = await scene.Church.AddTeamAsync("Some Committee", TeamType.Committee, scene.Ada);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            Visits(scene.Church, scene.AdaLogin).GetService<Abstractions.MyVisits.IGetMyVisitsService>()!.GetAsync(committee));
    }

    [Fact]
    public async Task Another_churchs_rows_never_appear()
    {
        var scene = await SceneAsync();
        await AddRuleAsync(scene.Church, "Yearly visit", scene.Team, Unit.Household, 365);
        var (quills, _) = await AddHouseholdAsync(scene.Church, "Quill", "Pat");
        await AddStandingAsync(scene.Church, scene.Team, scene.Ben, quills);

        var stranger = await NewChurchAsync();
        var strangerCaregiver = await stranger.AddPersonAsync("Sid", "Elsewhere", status: "Inactive");
        var strangerTeam = await stranger.AddTeamAsync("Stranger Elders", TeamType.Standing, strangerCaregiver);
        await AddRuleAsync(stranger, "Yearly visit", strangerTeam, Unit.Household, 365);
        var (strangerHome, _) = await AddHouseholdAsync(stranger, "Foreign", "Fay");
        await AddStandingAsync(stranger, strangerTeam, strangerCaregiver, strangerHome);

        var visits = await GetAsAdminAsync(scene);

        var everyone = visits.Others.SelectMany(o => o.Rows).ToList();
        Assert.Equal(["The Quill household"], everyone.Select(r => r.Subject.Name).ToArray());
        Assert.DoesNotContain(visits.Others, o => o.CaregiverName.Contains("Sid"));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            Visits(scene.Church, scene.Church.AdminLoginId).GetRequiredService<Abstractions.MyVisits.IGetMyVisitsService>().GetAsync(strangerTeam));
    }
}
