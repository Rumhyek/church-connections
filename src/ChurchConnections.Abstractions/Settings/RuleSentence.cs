namespace ChurchConnections.Abstractions.Settings;

/// <summary>
/// A Rule's sentence in the parts the editor draws, and the same words joined. Composed in one place in Domain so the
/// Rules list, the editor, Insights and every other page that names a Rule read it the same way.
/// </summary>
/// <param name="Who">Who is covered, for example "member or regular attender Person who is home bound". Reads "(no Membership status) Person" while none is chosen.</param>
/// <param name="Kind">The Kind part, for example "a visit or call", or "(no Kind)".</param>
/// <param name="Continuity">The Continuity wording, for example "the same Caregiver".</param>
/// <param name="Team">The Team's name.</param>
/// <param name="Interval">The Interval wording, for example "every month".</param>
/// <param name="ReasonLead">The words before the Reasons: "It counts Connections whose Reason is", or "It counts Connections of" when any Reason counts.</param>
/// <param name="Reasons">The Reasons part, for example "We Care or Hospital", or "any Reason".</param>
/// <param name="Text">The first sentence in full.</param>
/// <param name="ReasonText">The second sentence in full.</param>
public sealed record RuleSentence(
    string Who,
    string Kind,
    string Continuity,
    string Team,
    string Interval,
    string ReasonLead,
    string Reasons,
    string Text,
    string ReasonText);
