# Site map and workflows

The site from the top down: site map, then each page, then its sections. Written as the brief for prototyping. Terms in capitals are defined in [GLOSSARY.md](../GLOSSARY.md); the reasoning is in [concept.md](concept.md).

Nothing here fixes visual design. Sections are listed in order of importance, which is not necessarily their position on the page.

## Site map

| # | Page | Purpose | Designed first for | Roles |
| --- | --- | --- | --- | --- |
| 1 | Home | What needs my attention | Phone | All |
| 2 | Care list | A committee Team decides who is going to whom | Large screen | All |
| 2a | My visits | A Caregiver with Standing assignments sees whom to see next | Phone and large screen | All |
| 2b | Care sheet | The printed agenda for a Team's meeting, or a Caregiver's own list | Print | All |
| 2c | Households | The Coordinator gives each Household its Caregiver | Large screen | The Team's Coordinator, Admin |
| 3 | People | Find a Person or Household | Phone | All |
| 4 | Person | Everything about one Person | Phone | All |
| 5 | Log a Connection | Record a Connection in seconds | Phone | A Team's Coordinator, Admin, Caregivers with a Login |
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
- The verb that owns the current page is marked as current, and a plain trail under the bar says where you are, for example "Plan › Care list › We Care Committee". Each step but the last is a link.
- Insights appears under Plan only for an Admin.

**Large screen:** one top bar: Home at the left, the three verbs as large equal buttons in the center, Settings at the right. Plan and Look up open a full-width band under the bar.

**Phone:** the three verbs are a fixed bottom bar of three large buttons, Log largest. Plan and Look up open a sheet rising from the bottom. A slim top strip holds Home and Settings.

This was chosen from four prototyped designs. A sidebar listing all eight areas was passable; a menu-free Home hub and Team tabs as primary navigation were rejected. The prototypes are on the `prototype` branch.

**Signing in:** by invitation. The user enters their email and receives a 6-digit code, valid for 10 minutes. A device stays signed in for 90 days. There is no password and no self-registration.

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

1. **My Assignments.** If the user is a Caregiver: the Connections assigned to them, each loggable in one tap.
2. **Attention.** For Coordinators and Admins: temporary Circumstances up for review and Uncovered Persons. For Admins only, because Import is the Admin's job: Persons flagged by the last Import and a stale Import reminder.
3. **Log a Connection** and **Find a Person**, prominent.

**Phone:** sections stack in the order above. **Large screen:** My Assignments and Attention side by side.

### The page: a summary, then groups

Home is two parts: every number at the top, and the names behind each number below. The number read at the top is the heading found below.

- **The summary** is one card of figures and no names, in two labelled rows.
  - **To see:** the user's own Need, Overdue, Due soon and Current, across every Team they belong to.
  - **To decide,** for a Coordinator: "No one going" for each Committee Team they coordinate ("No Caregiver yet" for a Standing Team), Circumstances up for review, and Uncovered. An Admin also sees who the last Import flagged and the days since the last Import, marked as a warning once it is past the reminder age.
- **A figure jumps to its group** below and opens it. Current goes on to the user's list, and the Import age to Import in Settings.
- **The groups** are a column that open and close, in order of urgency, with the urgent ones already open: Needs, Overdue, Due soon. Then, under "As Coordinator": one group per coordinated Team for what has no one going, then Circumstances up for review, flagged by the last Import (Admin only), and Uncovered.
- **A row** in a group is a Person or Household that opens their page, with the same state shape and words as the Care list. A long group shows its first rows and a link onward to the list it came from.
- **Empty groups are left out,** and each part says so plainly when nothing is waiting ("Nobody on your lists is due. Everyone is Current.").
- **Someone who coordinates two Teams** sees a figure and a group for each, named by Team.
- There are no tabs: nothing is hidden behind a choice the user has to make first.

**Phone:** the summary, then one column of groups. **Large screen:** the user's own groups on the left and the Coordinator's on the right.

Home has no card per Team: Teams are reached from Plan, and Home is organised by what is waiting, not by Team.

This was chosen from six prototyped designs. The page began as "two hats", what I should see and what I should decide, and was then split into a summary and a detail. Figures that act as tabs, and a tab for each Team, were not chosen; nor were a single ranked "next up" list or a card per Team. The prototypes are on the `prototype` branch.

---

## 2. Care list

**Purpose:** a Team sees who needs a Connection and acts on it. The center of the product.

Teams plan their work in one of two ways, and each way has its own screen. The Team's Team type decides which: an Admin sets it on the Team in Settings.

| Team type | Example | The question | Screen |
| --- | --- | --- | --- |
| Committee | We Care Committee | Who should go to each Person? | Care list |
| Standing | Elders, Pastor | Which of my Households do I see next? | My visits |

A Team is one kind or the other, never a mix.

### Teams

Plan › Care list opens on the user's Teams, not on a list.

- **Your Teams** first, then **Other Teams**. One card per Team.
- Each card shows counts of Needs, Overdue, Due soon and Current, and how many due rows have no one going yet.
- Choosing a card opens that Team's Care list or My visits. "Care list" in the trail leads back here.

### Care list (Committee Teams)

The meeting works through an agenda one item at a time.

**Sections**

1. **Header.** The Team and period, counts of Needs, Overdue and Due soon, and Print Care sheet.
2. **The item.** One Person or Household, in one column, top to bottom:
   - state, name, how late or when due, and the Rule or the Need; Circumstances (subject to privacy);
   - the Timeline for the last months (see page 6 for the marks), with a sentence saying how long since the last completed Connection;
   - **Who is going?** Accept the Suggestion with one button, or choose another Caregiver; each shows how many they already hold.
3. **Step buttons.** Back, Skip for now, Logged, Next. They are the item's footer and are in view without scrolling on a standard laptop screen.
4. **Agenda.** Beside the item: every due row under headings Needs, Overdue and Due soon, with progress ("3 of 7 decided") and a button to jump to the next undecided row. It scrolls on its own, under headings that stay in place, so it works with a hundred rows. The current row is marked by a tint, a ring, bold text and an arrow.
5. **Finish.** When every row is decided or skipped: who is going to whom, grouped by Caregiver, and the skipped rows to go back to.

**Order:** Needs, then Overdue by Lateness, then Due soon. Current rows are not on the agenda.

**Large screen:** item and agenda side by side, filling the window; suitable for a projector. **Phone:** the item fills the screen, the step buttons are fixed above the bottom bar, and the agenda opens as an overlay.

This was chosen from four prototyped designs. One long list, columns per Caregiver, and a board of gaps were set aside.

### My visits (Standing Teams)

Each Caregiver works their own list, and may read the lists of the other Caregivers on the Team. Nobody decides who goes, and there is no plan to commit to: the Caregiver sees where they stand and logs visits as they happen. It does not depend on a meeting. When a Coordinator opens another Caregiver's list, the heading names that Caregiver ("Bernard's visits").

**Sections**

1. **Header.** The Team and period.
2. **Who to see next.** Counts by state, and the pace in plain words: "50 Households · about one visit every week".
3. **My list.** Every Household with a Standing assignment to me, in one ranked list: Overdue by Lateness, then Due soon, then Current by soonest due. Each row shows state, name, how late or when due, the last visit, Circumstances, a Timeline, and two actions: Log a visit, and Visited today.
4. **Other Caregivers.** One collapsed line each, in Team order, with counts by state. Opening one shows their list. No ranking or comparison of Caregivers.

A user who is not a Caregiver on the Team sees the Team's Caregivers' lists directly.

The header has Print Care sheets, and for the Team's Coordinator and Admins, Assign Households.

An Elder may hold around fifty Households, so the list must stay readable at that length.

This was chosen from three prototyped designs. A pace summary with "see next" cards, and columns by the month each Household falls due, were set aside.

### Care sheet

**Purpose:** leaders print copies, bring them to the meeting, and update the app afterwards. The sheet gives the whole picture of what should be discussed. It is its own page, designed for paper, and not the screen with a print style.

**Sections**

1. **Header.** Team, period, date printed.
2. **Counts.** Needs, Overdue, Due soon, Current, as numbers.
3. **Groups.** Needs, then Overdue, then Due soon, with clear space between them. The sheet is grouped by what is needed, not by Caregiver, because the meeting's purpose is to decide who goes.
4. **Each entry**, two lines:
   - Who; Why (the Rule or Need, and how late); Last visit (who and when); Going (the Caregiver, or a line to write on with the Suggestion's name in small italics beneath); Done (a checkbox, the narrowest column).
   - The Timeline for the last months, across the full width.
5. **Footer.** A legend for the marks.

**Standing Teams** print a set, not one sheet:

- **One sheet per Caregiver**, headed with their name, listing only their own Overdue and Due soon Households. There is no Going column, because the Caregiver is the one going.
- **A summary page** last: each Caregiver with their total Households and counts of Overdue, Due soon and Current, and a line for Households with no Caregiver yet. Counts only; nothing ranks the Caregivers.

**What the entries show:** Last visit is the last Connection that counted toward the Rule. The Timeline shows every Connection with the Household, from any Team.

**Rules:** one US Letter page for a committee Team's usual load, and one page per Caregiver for about a dozen due Households. Black and white safe. Fields not marked for print are omitted; Sensitive items show their neutral label.

**A Need's text prints** on the Care sheet, so the Team can decide who goes. If the Need's Reason is Sensitive, the sheet shows only the neutral label.

### Households (Standing Teams)

**Purpose:** the Team's Coordinator (for the Elders, the head Elder) gives each Household its Caregiver. The Rule sets how often; this page sets who, as Standing assignments. Coordinators and Admins only. Caregivers do not assign for themselves.

The Coordinator comes here rarely and for a reason, so the page leads with the reasons.

**Sections**

1. **Overview.** Each Caregiver in Team order with the number of Households they hold. When any Households have no Caregiver yet, that count comes first and is the most prominent thing on the page.
2. **What needs doing?** Four tasks, each a short guided flow with one step in view at a time:
   - **Give new Households a Caregiver.** One Household at a time. The Suggestion is the Caregiver holding the fewest, as one large button; the others are smaller buttons with their counts. "Accept all suggestions" shows what it would do before doing it.
   - **A Caregiver is stepping down.** Choose who; send all their Households to one Caregiver or spread them among the others.
   - **A new Caregiver is joining, or even out the load.** Choose who receives and how many; the app proposes which Households come from whom, taking from the largest loads, and the Coordinator can untick any.
   - **Move one Household.** Search by name, see its current Caregiver, choose the new one.
3. **See every Household.** Collapsed: every Household with its Caregiver, filterable, for reference.

**Rules**

- Every flow that moves more than one Household shows each Caregiver's count before and after, and waits for Confirm.
- Every change can be undone straight away.
- A Household keeps its visit history and its due date when its Caregiver changes.
- The app suggests; the Coordinator decides. It never assigns on its own.
- Counts of Households held are shown; nothing ranks or scores the Caregivers.
- Assignment is by Household. There are no districts or zones.

This was chosen from three prototyped designs. One table of every Household, and a board with a column per Caregiver, were set aside.

---

## 3. People

**Purpose:** find someone quickly.

**Sections**

1. **Search.** By name; results as you type.
2. **Browse.** By Household, with filters for Membership status, Circumstance, Team (as Caregiver), and state.
3. **Attention filters.** Uncovered; flagged by Import; Circumstances up for review.

**Phone:** search first, results as a list. **Large screen:** filters beside the results.

### The page: Households, with chips

The list is the Households. There is no separate search-results mode: one list, narrowed by typing or by pressing chips.

- **Search** is one large field at the top; the list narrows as you type.
- **Each Household is one card:** its name, its address quietly, and its members inside as rows. Each member opens their own page and shows their worst state by shape and word (or Uncovered), their current Circumstances, and their Membership status when it is not Member.
- **A member who matches is emphasized; the rest of the Household stays visible, quieter.** You find a wife by her husband's name. The Household says "1 of 4 matches".
- **One row of chips under the search field:** the three attention filters with their counts (Uncovered, Up for review, Flagged by Import), then the three states with their shapes, then More filters: Membership status, Circumstance, and Team (as Caregiver).
- **Chips combine:** within a group, any pressed chip counts; across groups, all must hold. A pressed chip shows by more than color.
- **A line always states the result** ("12 Households, 19 Persons"), with Clear filters when anything is on.
- **An attention chip adds its reason to each row:** the review date, or what the Import flagged.
- **Long lists:** Households are shown 15 at a time, with a button for more.

**Phone:** the chip row scrolls sideways; More filters opens a panel under it. **Large screen:** the More filters groups sit in a panel on the left, always open.

This was chosen from three prototyped designs. An A to Z directory by surname with a letter rail, and a page that opens on ready-made questions instead of a list, were not chosen. The prototypes are on the `prototype` branch.

On a phone the chip row stays on one line and scrolls sideways; it does not wrap.

Persons whose Membership status is not active (moved away, deceased) are left out unless the "Include inactive" chip is on. The "Flagged by Import" chip is shown to Admins only.

---

## 4. Person

**Purpose:** everything about one Person on one page.

**Sections**

1. **Who.** Name, photo if available, Household members (each opens their own page), contact details from the Source system (phone, email, address and birth date), Membership status.
2. **State.** Each Rule that covers this Person or their Household, with its state, last completed Connection, and assigned Caregiver. An Uncovered warning if no Rule applies.
3. **Timeline.** This Person's Timeline (see page 6 for the marks).
4. **Circumstances.** Current ones, with review dates for temporary ones. Add, end, extend.
5. **Preference.** Familiar Caregiver, different people, or a named Caregiver.
6. **Open Needs.** Raise or close one.
7. **As a Caregiver.** If this Person is on a Team: their Teams, Standing assignments, and current Assignments.
8. **Custom fields.**

**Actions:** Log a Connection with this Person; call or get directions from a phone.

### The page: a briefing, then the record

The page serves two moments, and gives each its own voice. A Caregiver about to visit reads a short briefing in sentences. A Coordinator keeping the record gets tools.

**Top.** The name, then Membership status, Household and address on one quiet line. Three large actions in a row: Log a Connection, Call, Directions. An action that cannot work (no phone, no address) says so in words and is not a dead button.

**Before you go.** A short list of plain statements, each with its picture, only those that apply, most important first:

1. One sentence per Rule, with its state shape: "Overdue: a monthly home bound visit was due 3 weeks ago. No one is going yet; Rosalind is suggested." Under it, the Team and the last completed Connection. The Uncovered warning if no Rule applies.
2. Each open Need.
3. **Last seen:** the most recent completed Connection, and a small one-line strip of the Timeline's marks.
4. **Good to know:** current Circumstances with their review dates, and the Preference as a sentence.
5. **Who is at home:** the other members of the Household, each opening their own page.

**Keep the record.** One column of collapsible groups, the same pattern as Home:

- **Timeline** first, always shown. It opens on the most recent months and scrolls back.
- **Care:** Circumstances (add, end, extend), Open Needs (raise, close), Preference (change).
- **About:** As a Caregiver (only if on a Team), Contact details, Custom fields.
- A closed group shows its count or its answer on its line ("Preference: Familiar Caregiver"), so most questions are answered without opening it. Groups with something in them start open.
- Gold is reserved for Log. Add and raise are quiet buttons.

**Phone:** the top and the briefing fill the first screen; Keep the record is one large button that opens the groups. **Large screen:** the briefing stays in view in a narrower left column, and the record is always open on the right.

This was chosen from three prototyped designs, then three variations of the winner's record side. A summary card over groups, and three tabs (Care, History, About), were not chosen; neither were the record as separate cards or as tabs. The prototypes are on the `prototype` branch.

---

## 5. Log a Connection

**Purpose:** record a Connection in a few seconds.

**Sections**

1. **Visitee.** Pre-filled when coming from a Care list row or a Person page. Otherwise search. Offer the rest of the Household to include.
2. **Caregiver.** Pre-filled with the signed-in user if they are a Caregiver, or with the assigned Caregiver. Otherwise pick from the Team.
3. **Details, all pre-filled and changeable.** Date (today), Kind (the Kind of the Rule being satisfied; Visit when there is none), Reason (from the Rule or Need being satisfied), Outcome (completed).
4. **Mood.** Arrival face and Departure face, five faces each, skippable. Shown only for Kinds with real interaction.
5. **Note.** Only if the Admin has enabled notes.
6. **Save.**

**Workflows**

- _From a due row:_ everything is filled; the user confirms. One tap.
- _From anywhere:_ choose Visitee, choose Caregiver, save. Two choices.
- _On behalf of a Caregiver:_ the Coordinator picks the Caregiver; Mood is recorded as secondhand if entered.
- _Correction:_ open a Connection from a Timeline, change or remove it.

**Phone:** a single screen, thumb-reachable, large targets. **Large screen:** a panel over the current page, so a Coordinator in a meeting does not lose their place.

### The form: pictures you tap

One screen, no steps and no dropdowns. Every choice is a row of large buttons with the current answer already pressed, so the screen reads top to bottom as a filled-in record and any answer changes with one tap.

1. **Who.** The Visitee's name and Household, with Change. The other members of the Household are name chips; a pressed chip is included.
2. **Kind.** Four tiles, each with the Kind's mark and word.
3. **When.** Today, Yesterday, or Another day, which reveals a date.
4. **Outcome.** Three tiles, each drawn as that Outcome's Timeline mark: filled, hollow, hollow with a slash.
5. **Mood.** Two rows of five faces, On arrival and On leaving. Untouched means skipped. Shown only for a completed Visit or Call.
6. **The rest, on one quiet line.** "By you · for Elder visit", with Change opening the Caregiver, the Reason and the Note.
7. **Save.** One full-width button that names what it saves, for example "Save Visit with the Pellworth household". On a phone it stays in reach above the bottom bar.

- A pressed button never shows by color alone: it also has a heavier edge and a check.
- Arriving with a Visitee, everything is pressed and the user taps Save. Arriving with none, Who opens as a search with the user's own due Persons first, and the rest is dimmed until a Visitee is chosen.
- Logging for another Caregiver says so beside Mood: it is recorded as secondhand.

This was chosen from three prototyped designs. The Connection written as one sentence with tappable words, and one question per screen, were not chosen. The prototypes are on the `prototype` branch.

**The large-screen panel** is this same form, in a dialog over the page the user is on, with that page dimmed behind it.

- Every link to Log opens it: the Log verb, and "Log a Connection" on a Person, a Care list row or a Timeline. Arriving from a Person, the Visitee is already chosen.
- It closes by its Close button, the Escape key, or selecting the dimmed page. The page behind is as it was left: scroll position, filters and selection.
- After saving, the dialog confirms what was saved and offers Log another, the Person's page, or closing.
- On a phone Log remains its own screen.

**The Outcome tiles** use the glossary words alone: Completed, Attempted, Declined. The picture on each tile carries the meaning, and the same three words appear on Timelines, the Care list and the Care sheet.

---

## 6. Timelines

**Purpose:** see many Persons over time and notice who has been quiet.

**Sections**

1. **Who and when.** Choose the set (a Team's Persons, a Caregiver's Standing assignments, a Household, a filter from People) and the span of time.
2. **Rows.** One row per Person:
   - a mark per Connection: a round badge with a picture of its Kind (house for a Visit, phone for a Call, envelope for a Card, speech bubble for a Message), in that Kind's color with a white edge. Completed is filled, attempted is hollow, declined is hollow with a slash. No initials; who and when is shown on selecting the mark;
   - a small dot on a mark when Mood was recorded, shown only to those allowed to see Mood;
   - all of a row's marks sit on one line and never stack;
   - a band per Circumstance;
   - empty space where nothing happened.
3. **Detail.** Selecting a mark shows that Connection; selecting a row opens the Person.

**Length:** a Timeline shows the last 12 months unless the Admin changes the Timeline length in Settings (6, 12, 18 or 24 months). The same length applies wherever a Timeline appears, including the Care list, My visits and the Care sheet.

**Scope:** a Timeline shows every Connection with the Person or Household, from any Team, wherever it appears.

**Large screen:** many rows, a year or more wide. **Phone:** a few rows, scrolling sideways; mainly reached per Person from page 4.

### The page: a square for each month

The Timelines page is a table, like a wall planner: one row per Person, one column per month. A blank stretch along a row is a quiet time, and a quiet season across several Households shows as an empty block.

- **Who:** chips for each Team, My Households (the user's Standing assignments) and Everyone, each with its count; other sets (another Caregiver's Standing assignments, a Household, a Circumstance) from a list beside them.
- **Order:** Quietest first (the default), A to Z, Most recent first. Quietest first puts the Person whose last completed Connection is oldest at the top, and anyone with none above them.
- **Span:** 6, 12, 18 or 24 months, starting at the Timeline length from Settings.
- **Quiet 3 months or more:** one chip that keeps only the rows whose last three months are empty.
- **A line always states the result:** "38 Persons, 6 with nothing in 12 months".
- **A cell** holds that month's marks side by side on one line. Up to three show; more than three show three and "+2", which opens the whole month. An empty month is a faint dot.
- **A Circumstance** is a thin band along the bottom of the months it spans, named once at its start.
- **Last:** a final column gives the last completed Connection in words ("3 weeks ago"). It is the same thing Quietest first sorts on, and it may be older than the span shown, so a yearly visit stays visible as "14 months ago" after its mark has left the table.
- **The key** is a card beside the table, one mark per line. Selecting a mark shows that Connection in the same card, so the rows never move.
- The month header and the name column stay in place while scrolling. All twelve months fit a laptop screen without scrolling sideways.

This page does not use the continuous Timeline drawn on the Person page, the Care list and the Care sheet; those keep it. The marks are the same everywhere.

This was chosen from three prototyped designs. A continuous chart sorted by silence, with the silence drawn and measured, gave this page its orderings and its key card. A summary of figures over groups by state was not chosen. The prototypes are on the `prototype` branch.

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

### The page: the whole picture on one screen

Insights shows one Rule at a time, with its Continuity and Interval comparisons next to each other, because tuning a Rule means weighing who goes against how often.

- **Rule:** chosen from a list at the top, beside the Rule's sentence.
- **Four charts in a grid:** Continuity above Interval; Lift on the left, Arrival trend on the right. Both Lift charts share one scale and both Arrival trend charts share another, so the two rows compare directly.
- **Lift** is a bar per pattern, starting at zero, in faces ("+0.7"). Each bar's label carries the count of Connections it rests on, and the pattern the Rule asks for is marked "This Rule".
- **Arrival trend** is a line per pattern over the Timeline length, against the five faces. Each line is named at its right end and differs by dash as well as color.
- **Not enough yet:** a pattern with fewer than 20 Connections with Mood shows a hatched placeholder and its count, never a bar or a line.
- **A sentence under every chart** states the finding in plain words, so the page can be read without reading the charts.
- **Coverage** runs along the bottom: the percent of covered Persons who were Current each month, and the count Uncovered each month, each with its sentence. Past months cannot be rebuilt, because states are computed and not stored, so the app saves one small count per Rule each month (covered, Current, Uncovered) from the day it goes live. The charts start empty and fill in month by month.
- **How to read this** is a card beside the charts: what Lift, Arrival trend, Continuity and Interval mean, the minimum count, and a reminder that one congregation produces small numbers and that a stated Preference outranks an inferred pattern.
- Insights never changes a Rule. The only action is a link to that Rule in Settings.
- Each chart has room to breathe; the page scrolls on a laptop instead of squeezing the charts to fit one screen.

This was chosen from three prototyped designs. A written report that could be read aloud gave this page its sentences. A table of every Rule at once was not chosen, and may return as a front page when there are more Rules than fit a list. The prototypes are on the `prototype` branch.

---

## 8. Settings

**Purpose:** the Admin configures the app. Used rarely.

**Sections**

1. **Rules.** Each Rule shown and edited as its sentence. Unit, covered Membership statuses and Circumstances, accepted Kinds and Reasons, Team, Continuity, Interval. A preview of who the Rule covers and who would be Uncovered.
2. **Teams.** Teams, their Team type, Caregivers and Coordinator. Standing assignments are set on the Team's Households page (page 2c).
3. **Lists.** Kinds, Reasons, Membership statuses, Circumstances (ongoing or temporary, default review period, Sensitive or not).
4. **Mood.** Anchor wording; which Kinds offer Mood.
5. **Timeline length.** How many months a Timeline shows: 6, 12, 18 or 24. Default 12.
6. **Privacy.** Per field: which Roles see it, what a Team Coordinator sees for their own Teams' Persons, and whether it prints. Notes on or off.
7. **Logins and Roles.** Invite, assign a Role, remove. Custom Roles.
8. **Import.** Upload, column mapping, preview of changes, history of Imports, reminder age.
9. **Fine tuning.** The church-wide values behind the lists and Insights. Each shows its default and a sentence on what it does. Each has a sensible range; a value outside it is refused with a message, not silently adjusted.
   - Due soon begins when a quarter of the Interval remains, never less than 2 days and never more than 30.
   - A small set is at most 3 Caregivers.
   - A Circumstance shows as up for review 7 days before its review date.
   - Insights shows a comparison only from 20 Connections with Mood.
   - Insights counts a Connection as a little late when it is up to half an Interval late, and very late beyond that.
   - Insights judges Continuity over a Person's last 3 completed Connections under the Rule: one Caregiver is same Caregiver, two or three with someone repeating is small set, all different is rotating.

**Workflow: Import**

1. Export the people list from the Source system as CSV.
2. Upload it. The remembered column mapping is applied; new columns are offered as Custom fields. The standard fields are the Source system's person ID, first and last name, phone, email, birth date (year-month-day, or month/day/year), Household ID, name and address, and Membership status.
3. Review the preview: new Persons, changed Persons, Persons no longer present.
4. Confirm. Persons no longer present are flagged for review and kept.

**Large screen only in design.**

### The page: a list down the side

Settings is the familiar settings layout: the nine sections in a list down the left, and the chosen section, alone, on the right.

- **The list** gives each section's name and one line on where it stands: "7 Rules across 3 Teams; 2 Uncovered", "Last one 79 days ago, past the 60-day reminder", "12 months". A line that is a warning carries a warning mark as well as its words.
- **Each section has its own address,** so another page can link straight to it, and to one Rule. Insights links to the Rule it is showing.
- **On a phone** the list is the first screen; a section opens over it with a link back.
- **Read first, then Edit.** Teams and Lists show their settings as plain facts. An Edit button turns one Team, or one list, into its form in place, with Save and Cancel. Cancel leaves it as it was. Only one is edited at a time.

**Rules.** The section lists every Rule as its sentence, grouped by Team, with how many Persons or Households it covers, and names anyone Uncovered at the top. Choosing a Rule opens an editor in which the sentence is the form: it is set in large type and each part that can change (who is covered, Kind, Continuity, Team, Interval) is an underlined control inside the sentence. Under it, "Who this Rule would cover" recounts as the sentence changes, names a few, and warns in plain words when a change would leave someone Uncovered. Save, Cancel, and Retire this Rule, which asks first and names anyone who would become Uncovered.

**Teams.** One Team per row, down the page: its Team type, Coordinator and Caregivers, with links to its Standing assignments and its Rules. Edit changes the name, Team type, Coordinator and Caregivers. The Team type is chosen here and is not worked out from the Team's Rules: Committee (the Team decides who goes each time and plans from the Care list) or Standing (each Caregiver keeps their own Households and works from My visits). The Coordinator is one of the Team's Caregivers and cannot be removed while Coordinator.

**Lists.** Kinds, Reasons, Membership statuses and Circumstances, one list per row, down the page. Adding a Kind means choosing its picture and color from a small fixed set, so it has a mark on a Timeline. Each word shows its flags in words (Sensitive, Active, ongoing or temporary and its review period) and what uses it. Edit changes the flags, adds a word, and removes a word nothing uses yet.

**Import** is the four steps of the workflow above, in order, with the remembered column mapping as a two-column table, the names behind each count in the preview, and the history of Imports below.

This was chosen from three prototyped designs. A front page of jobs in plain words, each opening a guided task, was not chosen. Nor was the whole configuration written out as one printable page of sentences, with a list of what needs attention at the top. The prototypes are on the `prototype` branch.

**Renaming a word.** A word on a list can be renamed at any time, in use or not. The rename shows everywhere at once, history included, and the form says what it touches before saving ("This renames it on 83 Connections and 1 Rule"). A Membership status that the Import maps to keeps its mapping, so the Source system's value still lands on it.

**Changing a Team's type** is allowed while the Team has Standing assignments, with a warning, and deletes nothing. Standing to Committee: the Standing assignments are kept but no longer used, and the form says how many. Committee to Standing: every Household starts with no Caregiver yet, and the form says so. Changing back restores the earlier Standing assignments.
