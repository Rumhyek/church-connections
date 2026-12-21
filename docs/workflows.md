# Site map and workflows

The site from the top down: site map, then each page, then its sections. Written as the brief for prototyping. Terms in capitals are defined in [GLOSSARY.md](../GLOSSARY.md); the reasoning is in [concept.md](concept.md).

Nothing here fixes visual design. Sections are listed in order of importance, which is not necessarily their position on the page.

## Site map

| # | Page | Purpose | Designed first for | Roles |
| --- | --- | --- | --- | --- |
| 1 | Home | What needs my attention | Phone | All |
| 2 | Care list | Who needs a Connection, who is going | Large screen, print | All |
| 3 | People | Find a Person or Household | Phone | All |
| 4 | Person | Everything about one Person | Phone | All |
| 5 | Log a Connection | Record a Connection in seconds | Phone | Coordinator, Admin, Caregivers with a Login |
| 6 | Timelines | Many Persons over time | Large screen | All |
| 7 | Insights | Is the care working | Large screen | Admin |
| 8 | Settings | Configure everything | Large screen | Admin |

**Reachable from everywhere:** Log a Connection (one tap on a phone), and search for a Person.

## Navigation

Navigation is by task, not by area. Three verbs carry everything a person comes to do, and the eight pages sit under them.

| Verb | Caption | Leads to |
| --- | --- | --- |
| **Plan** | Who needs a visit | Care list, Timelines, Insights |
| **Log** | Record a visit | Log a Connection, directly |
| **Look up** | Find someone | Person search, People, and from there a Person |

- **Log** is the most prominent of the three (gold) and sits in the center at every width.
- **Plan** and **Look up** open a set of large choices, each with one line saying what it is for. Look up opens with a search field.
- **Home** is reached from the app name. **Settings** sits apart from the verbs, quiet, for the Admin.
- The verb that owns the current page is marked as current, and a plain trail under the bar says where you are, for example "Plan › Care list".
- Insights appears under Plan only for an Admin.

**Large screen:** one top bar: Home at the left, the three verbs as large equal buttons in the center, Settings at the right. Plan and Look up open a full-width band under the bar.

**Phone:** the three verbs are a fixed bottom bar of three large buttons, Log largest. Plan and Look up open a sheet rising from the bottom. A slim top strip holds Home and Settings.

This was chosen from four prototyped designs. A sidebar listing all eight areas was passable; a menu-free Home hub and Team tabs as primary navigation were rejected. The prototypes are on the `prototype` branch.

**Signing in:** by invitation. The user enters their email and receives a link or code. There is no password and no self-registration.

## Principles for every page

- Pictures and color before words.
- No settings outside Settings.
- The three states (Current, Due soon, Overdue) look the same everywhere, and are distinguishable without color.
- Anything a Role may not see is absent or replaced by a neutral label; it is never shown grayed out with its content readable.
- Every page is usable on both a phone and a large screen, even where it is designed for one.

---

## 1. Home

**Purpose:** the signed-in user sees what needs attention and gets to it in one step.

**Sections**

1. **My Teams.** One card per Team the user belongs to or coordinates, each showing counts of Needs, Overdue, and Due soon. Opens that Team's Care list.
2. **My Assignments.** If the user is a Caregiver: the Connections assigned to them, each loggable in one tap.
3. **Attention.** For Coordinators and Admins: temporary Circumstances up for review, Persons flagged by the last Import, Uncovered Persons, a stale Import reminder.
4. **Log a Connection** and **Find a Person**, prominent.

**Phone:** sections stack in the order above. **Large screen:** Teams and Attention side by side.

---

## 2. Care list

**Purpose:** a Team sees who needs a Connection and decides who is going. The center of the product.

**Sections**

1. **Team and period.** Which Team this is; the period being planned (for example this month). Switch Team here.
2. **Summary.** How many Needs, Overdue, Due soon, Current. Any Uncovered warning.
3. **The list.** One row per Person or Household that is due under one of the Team's Rules.
   - Order: Needs, then Overdue by Lateness, then Due soon.
   - Each row shows: who, state, which Rule, last completed Connection and by whom, relevant Circumstances (subject to privacy), the assigned Caregiver or a Suggestion.
   - Row actions: accept or change the Caregiver; log a Connection; open the Person.
4. **Caregivers.** The Team's Caregivers with how many Assignments each holds this period, to balance the load.
5. **Print.** Care sheet for the whole Team, or one per Caregiver.

**Workflows**

- _Standing review (Elders):_ open the Team; rows are grouped by each Elder's Standing assignments; the meeting walks down the Overdue rows.
- _Period planning (We Care):_ open the Team for the coming month; accept or change the Suggestion on each row; print a Care sheet per Caregiver.
- _Logging in the meeting:_ as Caregivers report, the Coordinator taps the row and confirms.

**Large screen:** the full list with the Caregivers panel beside it; suitable for a projector. **Phone:** the list only, one row per card, read-mostly. **Print:** black and white safe; fields not marked for print are omitted; Sensitive items show their neutral label.

---

## 3. People

**Purpose:** find someone quickly.

**Sections**

1. **Search.** By name; results as you type.
2. **Browse.** By Household, with filters for Membership status, Circumstance, Team (as Caregiver), and state.
3. **Attention filters.** Uncovered; flagged by Import; Circumstances up for review.

**Phone:** search first, results as a list. **Large screen:** filters beside the results.

---

## 4. Person

**Purpose:** everything about one Person on one page.

**Sections**

1. **Who.** Name, photo if available, Household members (each opens their own page), contact details from the Source system, Membership status.
2. **State.** Each Rule that covers this Person or their Household, with its state, last completed Connection, and assigned Caregiver. An Uncovered warning if no Rule applies.
3. **Timeline.** This Person's Timeline (see page 6 for the marks).
4. **Circumstances.** Current ones, with review dates for temporary ones. Add, end, extend.
5. **Preference.** Familiar Caregiver, different people, or a named Caregiver.
6. **Open Needs.** Raise or close one.
7. **As a Caregiver.** If this Person is on a Team: their Teams, Standing assignments, and current Assignments.
8. **Custom fields.**

**Actions:** Log a Connection with this Person; call or get directions from a phone.

**Phone:** Who, State, and the Log action first; the rest below. **Large screen:** Timeline across the full width.

---

## 5. Log a Connection

**Purpose:** record a Connection in a few seconds.

**Sections**

1. **Visitee.** Pre-filled when coming from a Care list row or a Person page. Otherwise search. Offer the rest of the Household to include.
2. **Caregiver.** Pre-filled with the signed-in user if they are a Caregiver, or with the assigned Caregiver. Otherwise pick from the Team.
3. **Details, all pre-filled and changeable.** Date (today), Kind (the Caregiver's usual), Reason (from the Rule or Need being satisfied), Outcome (completed).
4. **Mood.** Arrival face and Departure face, five faces each, skippable. Shown only for Kinds with real interaction.
5. **Note.** Only if the Admin has enabled notes.
6. **Save.**

**Workflows**

- _From a due row:_ everything is filled; the user confirms. One tap.
- _From anywhere:_ choose Visitee, choose Caregiver, save. Two choices.
- _On behalf of a Caregiver:_ the Coordinator picks the Caregiver; Mood is recorded as secondhand if entered.
- _Correction:_ open a Connection from a Timeline, change or remove it.

**Phone:** a single screen, thumb-reachable, large targets. **Large screen:** a panel over the current page, so a Coordinator in a meeting does not lose their place.

---

## 6. Timelines

**Purpose:** see many Persons over time and notice who has been quiet.

**Sections**

1. **Who and when.** Choose the set (a Team's Persons, a Caregiver's Standing assignments, a Household, a filter from People) and the span of time.
2. **Rows.** One row per Person:
   - a mark per Connection: shape for Kind, Caregiver's initials, faces if recorded; attempted and declined marks look different from completed;
   - a band per Circumstance;
   - empty space where nothing happened.
3. **Detail.** Selecting a mark shows that Connection; selecting a row opens the Person.

**Large screen:** many rows, a year or more wide. **Phone:** a few rows, scrolling sideways; mainly reached per Person from page 4.

---

## 7. Insights

**Purpose:** let an Admin judge whether the Rules are serving people, and tune them.

**Sections**

1. **Choose a Rule.**
2. **Continuity.** Arrival trend and Lift compared across the Continuity patterns people actually experienced (same Caregiver, small set, rotating).
3. **Interval.** The same, compared across the Intervals actually achieved.
4. **How much this rests on.** The count of Connections behind each comparison, and "not enough yet" below the minimum.
5. **Coverage.** How many covered Persons were Current over time; how many were Uncovered.

**Never shown:** any ranking, score, or comparison of individual Caregivers.

**Large screen only in design;** readable on a phone.

---

## 8. Settings

**Purpose:** the Admin configures the app. Used rarely.

**Sections**

1. **Rules.** Each Rule shown and edited as its sentence. Unit, covered Membership statuses and Circumstances, accepted Kinds and Reasons, Team, Continuity, Interval. A preview of who the Rule covers and who would be Uncovered.
2. **Teams.** Teams, their Caregivers, Standing assignments.
3. **Lists.** Kinds, Reasons, Membership statuses, Circumstances (ongoing or temporary, default review period, Sensitive or not).
4. **Mood.** Anchor wording; which Kinds offer Mood.
5. **Privacy.** Per field: which Roles see it, and whether it prints. Notes on or off.
6. **Logins and Roles.** Invite, assign a Role, remove. Custom Roles.
7. **Import.** Upload, column mapping, preview of changes, history of Imports, reminder age.

**Workflow: Import**

1. Export the people list from the Source system as CSV.
2. Upload it. The remembered column mapping is applied; new columns are offered as Custom fields.
3. Review the preview: new Persons, changed Persons, Persons no longer present.
4. Confirm. Persons no longer present are flagged for review and kept.

**Large screen only in design.**
