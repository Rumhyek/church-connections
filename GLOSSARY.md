# Glossary

The words this project uses. Use them exactly in code, docs, issues and the interface. Where a synonym is listed under "Avoid", do not use it.

## People

**Person**
Anyone in the directory, whether or not they are a formal member of the church.
_Avoid:_ Member (as a noun for the record; it is a Membership status), Contact, Congregant.

**Household**
A group of Persons who live together. A Person belongs to one Household. A Household may be one Person.
_Avoid:_ Family.

**Membership status**
The single standing a Person has with the congregation, for example member, regular attender, child, inactive, moved away, deceased. The list is configurable. Each Person has exactly one.

**Circumstance**
Something true of a Person that affects the care they should receive, for example home bound, in hospital, recovering from an accident, new baby. A Person may have several at once. A Circumstance is either **ongoing** or **temporary**; a temporary one has a review date and prompts a leader to review it instead of expiring silently. Set by a leader. The list is configurable.
_Avoid:_ Tag, Flag, Status (alone).

**Preference**
A Person's stated wish about who visits them: a familiar Caregiver, different people, or a named Caregiver. Set by a leader from conversation. It outranks anything Insights implies.

**Caregiver**
The Person who makes a Connection. A Caregiver belongs to one or more Teams and does not need a Login.
_Avoid:_ Visitor (in a church this means a Sunday guest), Shepherd, Caller.

**Visitee**
The Person, or Persons, who receive a Connection.
_Avoid:_ Recipient, Member.

**Team**
A group of Caregivers who share responsibility for some kind of care, for example Elders, We Care Committee, Pastor. A Team may have one member. Every Team has a Team type and one Coordinator.

**Coordinator**
The one Caregiver on a Team who runs it. For that Team only, the Coordinator makes Assignments, sets Standing assignments, raises and closes Needs, logs Connections on its Caregivers' behalf, and corrects its Connections. Coordinator is a position on a Team, not a Role; a Person may coordinate more than one Team.

**Team type**
How a Team works, chosen by the Admin on the Team. A **Committee** decides who goes each time and plans from the Care list. In a **Standing** Team each Caregiver keeps their own Households and works from My visits.
_Avoid:_ Group, Committee (as the general term).

## Connections

**Connection**
One deliberate pastoral contact between a Caregiver and one or more Visitees. It records the date, a Kind, a Reason, an Outcome, the Team it was made for, and optionally Mood. The Team comes from the Rule or Need it satisfies, or is chosen when there is neither.
_Avoid:_ Visit (as the general term), Contact, Touch.

**Kind**
How a Connection was made: visit, call, card, and so on. Configurable. Each Connection has one. Each Kind has a picture and a color, chosen from a fixed set, which is its mark on a Timeline.

**Visit**
The in-person Kind of Connection. Not a synonym for Connection.

**Reason**
Why a Connection was made: elder visit, We Care, hospital, bereavement, new member, and so on. Configurable. Each Connection has one.

**Outcome**
What happened: **completed**, **attempted** (the Caregiver tried and did not reach the Visitee), or **declined**. Only a completed Connection counts toward a Rule.

**Need**
A one-off request for a Connection with a Person, for something not worth a Circumstance. A Need belongs to one Team, whose Care list or My visits it appears on, and carries a Reason, which may be Sensitive. It is raised by that Team's Coordinator or an Admin. It closes when a completed Connection is logged from it, or when its Team's Coordinator or an Admin closes it by hand. An attempted or declined Connection leaves it open, and no other Connection closes it.

## Rules

**Rule**
One sentence stating the care the church intends: _[these Persons or Households] should receive [this Kind] from [Continuity] in [this Team] every [interval]._ A Rule selects whom it covers by Membership status and Circumstance, and states which Kinds and Reasons it accepts.

**Unit**
Whether a Rule targets Persons or Households. A Household Rule is satisfied by a Connection with any of the Household's Persons, or with a subset the Rule names.

**Continuity**
A Rule's choice about who should go: **same Caregiver**, **small set** (two or three taking turns), **rotate** (someone different each time), or **any**.

**Interval**
How often a Rule expects a Connection.

**Current / Due soon / Overdue**
The three states of a Person or Household under one Rule. Current: a completed Connection falls inside the Interval. Due soon: the Interval is about to run out. Overdue: it has. For someone never visited, the Interval is counted from the day the Rule began covering them. How early Due soon begins is a Fine tuning value.

**Lateness**
How far past due something is, as a proportion of the Rule's Interval. A monthly Connection two weeks late is later than a yearly one two weeks late.

**Uncovered**
A Person with an active Membership status whom no Rule covers. Always shown as a warning.

**Standing assignment**
A lasting pairing of a Caregiver with a Household (or, as an exception, a single Person) on a Team. Elders have these. Set by the Team's Coordinator or an Admin.

**Assignment**
A decision that a particular Caregiver will make a particular due Connection. Made by people, usually in a meeting. It lasts until that Connection is completed or someone changes it.

**Suggestion**
The app's proposal of which Caregiver should go next, from Continuity, history, and Preference. A person always confirms or overrides it.

## Views

**Care list**
A Team's view of who needs a Connection and who is going. The center of the product.
_Avoid:_ Dashboard, Meeting view, Report.

**My visits**
A Caregiver's own view of their Standing assignments, ranked by who to see next. A Team whose Team type is Standing gets this in place of a Care list. Opened for another Caregiver, its heading names them.

**Care sheet**
The printed agenda for a Team's meeting: one page, grouped by Needs, Overdue and Due soon, with room to write who is going. A Team whose Caregivers hold Standing assignments prints one sheet per Caregiver and a summary page.

**Timeline**
A picture of Connections over time: one row per Person, a mark per Connection showing its Kind, a band per Circumstance, and empty space where nothing happened.

## Mood

**Mood**
The Caregiver's impression of how the Visitee seemed, on a scale of five faces. Always optional.

**Arrival face / Departure face**
The Mood at the start and at the end of a Connection.

**Anchor**
The short fixed phrase attached to each face so that different Caregivers mean roughly the same thing by it.

**Lift**
Departure face minus Arrival face: the apparent effect of one Connection.

**Arrival trend**
How a Person's Arrival faces move over time: a rough picture of how they are doing.

**Insights**
Comparisons of Mood across Continuity patterns and Intervals, per Rule, for an Admin to read. Insights never changes a Rule and never ranks Caregivers.

## Access

**Login**
An account for someone who uses the app. Given by invitation. Independent of being a Caregiver.

**Role**
What a Login may see and do. The built-in Roles are Admin and Viewer; a church can add its own. Two things do not depend on Role: a Caregiver with a Login can log and correct their own Connections, and a Team's Coordinator has the Coordinator's abilities on that Team.

**Admin**
The Role that can do everything, including Settings. Configures Rules, lists, and privacy, rarely.

**Viewer**
The read-only Role: Care lists and Timelines.

**Fine tuning**
The church-wide values an Admin can adjust in Settings: when Due soon begins, how large a small set is, how early a Circumstance shows as up for review, and how Insights groups and counts Connections.

**Sensitive**
A mark on a Reason or Circumstance that makes it display as a neutral label to those without access to it. Access is set per Role, and separately for a Team's Coordinator on the Persons of the Teams they coordinate.

## Import

**Source system**
The church management system the directory comes from. ShelbyNext Membership for the first congregation. It is the master for contact details.

**Import**
Bringing the directory in from the Source system. An Import updates existing Persons, matched on the Source system's own person ID, and never duplicates them.

**Custom field**
A column from the Source system kept on the Person beyond the standard fields.
