# Concept

What Church Connections is, system by system. Terms in capitals are defined in [GLOSSARY.md](../GLOSSARY.md). Pages and their layout are in [workflows.md](workflows.md). Decisions that are hard to reverse are in [adr/](adr/).

This document describes the whole concept. It does not say what gets built first; that is the backlog's job.

## Purpose

A congregation intends to care for everyone: elders visit their households, a care committee visits shut-ins, the pastor visits the sick and the new. In practice people are missed, because the intention lives in several heads and a few paper lists.

Church Connections holds the intention as Rules, holds what actually happened as Connections, and shows the difference to the people who can act on it.

## Who uses it

| Who | What they do | How often |
| --- | --- | --- |
| **Admin** | Sets up Rules, lists, privacy, Logins, and Imports. | Rarely |
| **Coordinator** | The one Caregiver who runs a Team. For that Team: logs Connections, often on a Caregiver's behalf, makes Assignments, raises Needs. Also sets Circumstances and Preferences. | Weekly, and at meetings |
| **Viewer** | Reads Care lists and Timelines. | At meetings |
| **Caregiver** | Visits people. Not required to use the app at all; may log their own Connections if they have a Login. | Never, or on the move |

Most Caregivers report what they did by word of mouth, by text, or at the meeting, and a Coordinator records it. The meeting itself is a normal time to enter data.

The app is built for one congregation. Data is scoped to a church so that others can be added later; nothing else about serving many churches is designed yet.

## Systems

### 1. People and Households

- Every Person comes from the Source system by Import. The Source system is the master for names, addresses, phone numbers, email addresses and birth dates.
- This app adds what the Source system does not hold: Membership status as this app uses it, Circumstances, Preference, Team membership, Standing assignments.
- A Person belongs to one Household.
- Each Person has exactly one Membership status and any number of Circumstances.
- A temporary Circumstance has a review date. When the date arrives a leader is prompted to end or extend it. It never disappears on its own.
- Leaders set Membership status and Circumstances. They are the main way the app learns that someone's care should change.

### 2. Connections

A Connection records:

| Field | Required | Default |
| --- | --- | --- |
| Visitee (one or more Persons) | Yes | From the row it was logged from |
| Caregiver | Yes | The signed-in user, if they are a Caregiver |
| Date | | Today |
| Kind | | The Kind of the Rule being satisfied; Visit when there is none |
| Reason | | From the Rule or Need being satisfied |
| Outcome | | Completed |
| Arrival face, Departure face | | Blank |
| Note | | Off unless the Admin enables notes |

- Logging should take a few seconds. From a due row on a Care list it is a single confirmation.
- Only a completed Connection counts toward a Rule. Attempted and declined Connections appear on the Timeline so effort is visible.
- One Connection may cover several Persons, typically a Household.
- A Coordinator can correct or remove a Connection. The app keeps who logged and who changed each record. This history is not shown in daily use.

### 3. Rules

A Rule is one sentence:

> **[These Persons or Households]** should receive **[this Kind]** from **[Continuity]** in **[this Team]** every **[Interval]**.

Examples:

- Home-bound Persons should receive a visit from a small set of We Care Committee members every month.
- Every member Household should receive a visit from the same Elder every year.
- New members should receive a visit from the Pastor within 30 days.
- Persons in hospital should receive a visit or call from any Pastor or Elder every week.

How Rules behave:

- A Rule selects whom it covers by Membership status and Circumstance.
- A Rule declares its Unit: Person or Household.
- A Rule states which Kinds it accepts, and optionally which Reasons.
- Each Rule is tracked independently. A Person may be Current under one and Overdue under another.
- A Connection counts toward every Rule that accepts it. Whether a hospital visit also satisfies the yearly pastoral Rule is decided by what the yearly Rule accepts.
- Any Person with an active Membership status whom no Rule covers is Uncovered, and is shown as a warning. This is the quietest way to miss someone.
- Rules are shown and edited as sentences, not as a logic builder.
- The app ships with defaults that fit the first congregation, so it is useful before anyone configures anything.

**Needs.** A Team's Coordinator, or an Admin, can raise a one-off Need on a Person for something not worth a Circumstance. It belongs to that Team, carries a Reason, and appears at the top of the Team's Care list or My visits. It closes when a completed Connection is logged from it, or when it is closed by hand; an attempted or declined Connection leaves it open, and no other Connection closes it. Circumstances with Rules are the main path for events such as a hospital stay; Needs are the fallback.

### 4. Assignment and Suggestions

- **Standing assignments.** Under a Rule with "same Caregiver" Continuity, each Household has a Caregiver for the long term. Elders work this way. A single Person can be given a different Caregiver as an exception.
- **Assignments.** For other Rules, the Team decides who goes, period by period. The We Care Committee does this monthly in its Care list.
- **Suggestions.** The app proposes a Caregiver for each due Connection using:
  1. the Person's Preference, if set;
  2. the Rule's Continuity and who has gone before;
  3. how much each Caregiver already has.
- The app never assigns on its own. A person confirms or overrides every Suggestion.

### 5. Care list

The center of the product. A Care list is always opened for one Team.

- It lists that Team's Needs, then Overdue by Lateness, then Due soon.
- Each row has one of three states (Current, Due soon, Overdue), shown by color on screen and by shape or label in print.
- Assigning for the coming period happens in the Care list.
- A Connection can be logged straight from a row.
- It prints as a Care sheet: one for the whole Team, and one per Caregiver listing their own Assignments.
- Print obeys the privacy settings. A sheet left on a table must not disclose anything marked not for print.

### 6. Timeline

- **One Person:** a horizontal line of time. Each Connection is a mark whose shape shows the Kind, with the Caregiver's initials and the faces if recorded. Circumstances are bands along the line. Gaps are left empty so a long silence is obvious.
- **Many Persons:** the same thing stacked in rows, so a Team sees who has been quiet.

### 7. Mood and Insights

Mood exists to tune the Rules over time. The motivating question: is a Person better served by the same Caregiver each time, by two consistent Caregivers, or by someone different? The church does not want to assume the answer.

**Capture**

- Five faces, each with a fixed Anchor phrase (for example distressed, low, neutral, content, joyful). The Admin can reword the Anchors.
- Two taps: Arrival face and Departure face. Both optional.
- Mood is the Caregiver's own impression. It is offered only for Kinds with real interaction (a visit or a call, not a card).
- The record notes whether the Caregiver entered Mood personally or a Coordinator entered it from a report.

**Derived signals**

- **Arrival trend:** how the Person seems to be doing over time.
- **Lift:** Departure minus Arrival, the apparent effect of one Connection.

**Insights**

- Compares groups per Rule: by Continuity pattern actually experienced, and by Interval actually achieved.
- Shows how many Connections each comparison rests on.
- Shows "not enough yet" below a minimum count.
- Never changes a Rule. An Admin reads it and decides.
- Never ranks or scores individual Caregivers.

**Limits to keep in view.** One congregation produces small numbers, and the faces are subjective. Insights shows patterns worth discussing, not proof. A Person's stated Preference always outranks an inferred pattern.

### 8. Import

- The Source system for the first congregation is ShelbyNext Membership.
- An Admin exports the people list from the Source system as CSV and uploads it.
- Column mapping is set once and remembered. Unmapped columns can become Custom fields.
- Persons are matched on the Source system's own person ID, so a repeat Import updates and never duplicates. The ShelbyNext Membership export is taken to carry a stable person ID.
- Before anything is applied, the app shows what will change: new, changed, and no longer present.
- A Person missing from a new export is kept with their full history and flagged for a leader to set the right Membership status. Nothing is deleted automatically.
- The app reminds an Admin when the last Import is older than a set age (monthly by default). Import is the Admin's job, so Coordinators are not shown it.
- Other Source systems are added as further mappings of the same Import.

**No automatic sync.** There will be no API import from ShelbyNext Membership. Import is a manual upload of an exported file.

### 9. Access and privacy

- A Login is given by invitation only. Signing in uses no password: a 6-digit emailed code, valid for 10 minutes. A device stays signed in for 90 days.
- The built-in Roles are Admin and Viewer. A church can add custom Roles. A custom Role may be given any of three permissions: see Care lists, see Timelines, see Insights. Changing Settings, including Import, belongs to the Admin alone. Permissions are designed so more can be added without rework.
- Coordinator is not a Role. It is a position on a Team, held by one of its Caregivers, and its abilities apply to that Team only. Circumstances and Preferences belong to a Person, so any Team's Coordinator or an Admin may set them. Membership status is set by Import, or by an Admin.
- A Caregiver with a Login can log and correct their own Connections, whatever their Role.
- The first Admin is named in the deployment's configuration.
- What is private is configured, not fixed:
  - Each recordable field (note, Mood, Reason, Circumstance, each Custom field) has a setting for which Roles see it and whether it may appear in print.
  - Beside the Roles there is one more column, Team Coordinator: what a Coordinator sees for Persons on the Teams they coordinate, whatever their Role. Without it a Coordinator could raise a Need whose Reason they cannot read.
  - A Reason or Circumstance can be marked Sensitive. Roles without access see a neutral label such as "care need".
- Free-text notes are off by default. The starting position is to record structured facts and leave pastoral confidences out; the congregation can open this up as trust in the tool grows.

### 10. Settings

One area, for the Admin, used rarely. Daily use contains no settings. It holds: Rules, Kinds, Reasons, Membership statuses, Circumstances, Mood Anchors, Teams, privacy, Roles and Logins, Import.

## Devices

One responsive website. No installed program is assumed.

- **Large screen first:** Care list, Timelines, Insights, Settings. These are used at a desk, on a projector, and in print.
- **Phone first:** Home, People, Person, Log a Connection. These are used on the move for lookups and logging.

Every page is readable on both.

## Outside the concept

- Use by the whole congregation.
- Messaging, reminders to Caregivers, or scheduling of appointments.
- Attendance, giving, or anything else the Source system already does.
- Editing contact details here and sending them back to the Source system.
- Scoring, ranking, or reporting on individual Caregivers.

## Open questions

1. **Transactional email provider and Azure service tiers.** See [architecture.md](architecture.md).
