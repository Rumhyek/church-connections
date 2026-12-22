using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Settings;

namespace ChurchConnections.Tests.Access;

/// <summary>The pure privacy step, tested directly with invented settings and no database.</summary>
public class FieldAccessTests
{
    private const int AdminRole = 1;
    private const int ViewerRole = 2;
    private const int CustomRole = 3;

    private static FieldRule Rule(int[] roles, bool coordinator = false, bool print = true) => new(roles.ToHashSet(), coordinator, print);

    private static FieldPrivacySettings Settings(
        bool notes = true, Func<BuiltInField, FieldRule>? rules = null, IReadOnlyDictionary<int, FieldRule>? custom = null)
    {
        rules ??= _ => Rule([AdminRole]);
        return new FieldPrivacySettings(
            notes, Enum.GetValues<BuiltInField>().ToDictionary(f => f, rules), custom ?? new Dictionary<int, FieldRule>());
    }

    private static FieldAccess As(
        int role, FieldPrivacySettings settings, FieldContext context = FieldContext.Screen, bool onCoordinatedTeam = false) =>
        FieldAccess.Create(settings, role, role == AdminRole, onCoordinatedTeam, context);

    [Theory]
    [InlineData(BuiltInField.Note)]
    [InlineData(BuiltInField.Mood)]
    [InlineData(BuiltInField.Reason)]
    [InlineData(BuiltInField.Circumstance)]
    [InlineData(BuiltInField.SensitiveItems)]
    public void Each_built_in_field_is_present_for_a_Role_that_may_see_it_and_absent_for_one_that_may_not(BuiltInField field)
    {
        var settings = Settings(rules: f => f == field ? Rule([ViewerRole]) : Rule([AdminRole]));

        Assert.True(As(ViewerRole, settings).CanSee(field));
        Assert.False(As(CustomRole, settings).CanSee(field));
        foreach (var other in Enum.GetValues<BuiltInField>().Where(f => f != field))
        {
            Assert.False(As(ViewerRole, settings).CanSee(other));
        }
    }

    [Fact]
    public void An_Admin_on_screen_sees_every_field_whatever_the_settings_and_the_Role_row_does_not_list_them()
    {
        var settings = Settings(rules: _ => Rule([ViewerRole], print: false), custom: new Dictionary<int, FieldRule> { [7] = Rule([ViewerRole]) });
        var admin = As(AdminRole, settings);

        Assert.All(Enum.GetValues<BuiltInField>(), field => Assert.True(admin.CanSee(field) || field == BuiltInField.Note && !settings.NotesEnabled));
        Assert.True(admin.CanSeeCustomField(7));
        Assert.True(admin.SensitiveInFull);
    }

    [Fact]
    public void In_print_a_field_not_marked_for_print_is_absent_for_every_Role_an_Admin_included()
    {
        var settings = Settings(rules: _ => Rule([AdminRole, ViewerRole], print: false));

        Assert.False(As(AdminRole, settings, FieldContext.Print).CanSee(BuiltInField.Reason));
        Assert.False(As(ViewerRole, settings, FieldContext.Print).CanSee(BuiltInField.Reason));
        Assert.True(As(ViewerRole, settings).CanSee(BuiltInField.Reason));
    }

    [Fact]
    public void In_print_a_field_marked_for_print_is_present_for_a_Role_that_may_see_it_and_absent_for_one_that_may_not()
    {
        var settings = Settings(rules: _ => Rule([ViewerRole], print: true));

        Assert.True(As(ViewerRole, settings, FieldContext.Print).CanSee(BuiltInField.Reason));
        Assert.False(As(CustomRole, settings, FieldContext.Print).CanSee(BuiltInField.Reason));
    }

    [Fact]
    public void A_Sensitive_Reason_for_a_Role_without_access_is_the_neutral_label_with_no_name_and_no_identifier()
    {
        var settings = Settings(rules: f => f == BuiltInField.Reason ? Rule([ViewerRole, CustomRole]) : Rule([ViewerRole]));

        var replaced = As(CustomRole, settings).Reason(41, "Bereavement", isSensitive: true);
        var shown = As(ViewerRole, settings).Reason(41, "Bereavement", isSensitive: true);

        Assert.Equal(new LabelledItem(null, "care need", true), replaced);
        Assert.DoesNotContain("Bereavement", replaced!.Label);
        Assert.Equal(new LabelledItem(41, "Bereavement", false), shown);
    }

    [Fact]
    public void A_Sensitive_Circumstance_is_replaced_for_a_Role_without_access_and_shown_for_one_with_it()
    {
        var settings = Settings(rules: f => f == BuiltInField.SensitiveItems ? Rule([ViewerRole]) : Rule([ViewerRole, CustomRole]));

        Assert.Equal(LabelledItem.Replacement, As(CustomRole, settings).Circumstance(9, "Grieving", true));
        Assert.Equal(new LabelledItem(9, "Grieving", false), As(ViewerRole, settings).Circumstance(9, "Grieving", true));
    }

    [Fact]
    public void A_Reason_that_is_not_Sensitive_is_untouched_for_a_Role_without_Sensitive_access()
    {
        var settings = Settings(rules: f => f == BuiltInField.Reason ? Rule([CustomRole]) : Rule([ViewerRole]));

        Assert.Equal(new LabelledItem(3, "Hospital", false), As(CustomRole, settings).Reason(3, "Hospital", false));
    }

    [Fact]
    public void Hiding_the_Circumstance_field_hides_every_Circumstance_Sensitive_or_not()
    {
        var settings = Settings(rules: _ => Rule([ViewerRole]));
        var access = As(CustomRole, settings);

        Assert.Null(access.Circumstance(1, "Home bound", false));
        Assert.Null(access.Circumstance(9, "Grieving", true));
    }

    [Fact]
    public void Sensitive_items_in_print_with_the_print_flag_off_are_the_neutral_label_even_for_a_Role_with_access()
    {
        var settings = Settings(rules: f => f == BuiltInField.SensitiveItems ? Rule([ViewerRole], print: false) : Rule([ViewerRole], print: true));

        Assert.Equal(LabelledItem.Replacement, As(ViewerRole, settings, FieldContext.Print).Reason(41, "Bereavement", true));
        Assert.Equal(new LabelledItem(41, "Bereavement", false), As(ViewerRole, settings).Reason(41, "Bereavement", true));
        Assert.Equal(LabelledItem.Replacement, As(AdminRole, settings, FieldContext.Print).Circumstance(9, "Grieving", true));
    }

    [Fact]
    public void Mood_hidden_leaves_both_faces_absent_and_no_sign_that_Mood_was_recorded()
    {
        var hidden = As(CustomRole, Settings(rules: _ => Rule([ViewerRole])));
        var shown = As(ViewerRole, Settings(rules: _ => Rule([ViewerRole])));

        Assert.Null(hidden.Mood(2, 4, true));
        Assert.Equal(new MoodReading(2, 4, true), shown.Mood(2, 4, true));
        Assert.Null(shown.Mood(null, null, true));
    }

    [Fact]
    public void Notes_off_return_no_note_to_any_Role_an_Admin_included_and_notes_on_follow_the_field()
    {
        var off = Settings(notes: false, rules: _ => Rule([AdminRole, ViewerRole]));
        var on = Settings(notes: true, rules: f => f == BuiltInField.Note ? Rule([ViewerRole]) : Rule([AdminRole]));

        Assert.Null(As(AdminRole, off).Note("kept"));
        Assert.Null(As(ViewerRole, off).Note("kept"));
        Assert.Equal("kept", As(ViewerRole, on).Note("kept"));
        Assert.Null(As(CustomRole, on).Note("kept"));
        Assert.Equal("kept", As(AdminRole, on).Note("kept"));
        Assert.False(As(AdminRole, off).CanSee(BuiltInField.Note));
    }

    [Fact]
    public void Two_Custom_fields_with_different_settings_each_follow_their_own()
    {
        var settings = Settings(custom: new Dictionary<int, FieldRule>
        {
            [1] = Rule([ViewerRole], print: true),
            [2] = Rule([AdminRole], print: false),
        });
        var viewer = As(ViewerRole, settings);

        Assert.Equal("a", viewer.CustomField(1, "a"));
        Assert.Null(viewer.CustomField(2, "b"));
        Assert.False(As(AdminRole, settings, FieldContext.Print).CanSeeCustomField(2));
        Assert.True(As(ViewerRole, settings, FieldContext.Print).CanSeeCustomField(1));
    }

    [Fact]
    public void A_custom_Role_follows_the_settings_given_to_it()
    {
        var settings = Settings(rules: f => f == BuiltInField.Reason ? Rule([CustomRole]) : Rule([AdminRole]));

        Assert.True(As(CustomRole, settings).CanSee(BuiltInField.Reason));
        Assert.False(As(CustomRole, settings).CanSee(BuiltInField.Mood));
    }

    [Fact]
    public void A_field_ticked_in_the_Team_Coordinator_column_is_present_on_a_coordinated_Team_and_absent_elsewhere()
    {
        var settings = Settings(rules: f => f == BuiltInField.Reason ? Rule([AdminRole], coordinator: true) : Rule([AdminRole]));

        Assert.True(As(ViewerRole, settings, onCoordinatedTeam: true).CanSee(BuiltInField.Reason));
        Assert.False(As(ViewerRole, settings, onCoordinatedTeam: false).CanSee(BuiltInField.Reason));
        Assert.False(As(ViewerRole, settings, onCoordinatedTeam: true).CanSee(BuiltInField.Mood));
    }

    [Fact]
    public void A_field_ticked_for_a_Role_and_not_in_the_column_is_still_present_for_a_Coordinator_holding_that_Role()
    {
        var settings = Settings(rules: _ => Rule([ViewerRole], coordinator: false));

        Assert.True(As(ViewerRole, settings, onCoordinatedTeam: true).CanSee(BuiltInField.Reason));
    }

    [Fact]
    public void In_print_a_field_ticked_in_the_column_and_not_marked_for_print_is_absent_and_the_column_never_adds_a_field_to_paper_by_itself()
    {
        var notForPrint = Settings(rules: _ => Rule([AdminRole], coordinator: true, print: false));
        var forPrint = Settings(rules: _ => Rule([AdminRole], coordinator: true, print: true));
        var columnNotTicked = Settings(rules: _ => Rule([AdminRole], coordinator: false, print: true));

        Assert.False(As(ViewerRole, notForPrint, FieldContext.Print, onCoordinatedTeam: true).CanSee(BuiltInField.Reason));
        Assert.True(As(ViewerRole, forPrint, FieldContext.Print, onCoordinatedTeam: true).CanSee(BuiltInField.Reason));
        Assert.False(As(ViewerRole, columnNotTicked, FieldContext.Print, onCoordinatedTeam: true).CanSee(BuiltInField.Reason));
    }

    [Fact]
    public void Sensitive_items_for_a_Coordinator_with_no_Sensitive_Role_access_follow_the_columns_Sensitive_row()
    {
        FieldPrivacySettings WithSensitiveColumn(bool ticked) => Settings(rules: f => f == BuiltInField.SensitiveItems
            ? Rule([AdminRole], coordinator: ticked)
            : Rule([ViewerRole], coordinator: true));

        var ticked = WithSensitiveColumn(true);
        var notTicked = WithSensitiveColumn(false);

        Assert.Equal(new LabelledItem(41, "Bereavement", false), As(ViewerRole, ticked, onCoordinatedTeam: true).Reason(41, "Bereavement", true));
        Assert.Equal(LabelledItem.Replacement, As(ViewerRole, notTicked, onCoordinatedTeam: true).Reason(41, "Bereavement", true));
        Assert.Equal(LabelledItem.Replacement, As(ViewerRole, ticked, onCoordinatedTeam: false).Reason(41, "Bereavement", true));
    }

    [Fact]
    public void A_scope_sees_a_Connections_fields_through_the_column_when_any_Visitee_is_on_a_coordinated_Team_and_follows_the_Role_alone_otherwise()
    {
        var settings = Settings(rules: f => f is BuiltInField.Reason or BuiltInField.Mood ? Rule([AdminRole], coordinator: true) : Rule([AdminRole]));
        var scope = new FieldAccessScope(settings, ViewerRole, false, new HashSet<int> { 10, 11 }, FieldContext.Screen);

        Assert.True(scope.For([5, 11]).CanSee(BuiltInField.Mood));
        Assert.False(scope.For([5, 6]).CanSee(BuiltInField.Mood));
        Assert.False(scope.ForRoleAlone().CanSee(BuiltInField.Reason));
        Assert.True(scope.For(10).CanSee(BuiltInField.Reason));
    }

    [Fact]
    public void A_Viewer_who_coordinates_nothing_gets_nothing_from_the_column()
    {
        var settings = Settings(rules: _ => Rule([AdminRole], coordinator: true));
        var scope = new FieldAccessScope(settings, ViewerRole, false, new HashSet<int>(), FieldContext.Screen);

        Assert.False(scope.For(10).CanSee(BuiltInField.Reason));
    }
}
