# UI prototype (throwaway)

This is a **throwaway** clickable prototype. It is not the product, it is not built to the coding standards, and it will be deleted once its questions are answered. Nothing is saved; all data is invented and every name is fictional.

## Questions

1. **What should the navigation look like?** Settled: **D, "Three verbs"** (Plan, Log, Look up). It is now the only navigation, in `Components/Shells/ShellD.razor`. The other three designs are in git history on this branch.
2. **What should the Care list look like?** Direction chosen: **C, "One at a time"**, now the default. A, B and D stay registered so they can still be compared. C is being refined from the owner's notes.

## Run it

```
dotnet run --project prototype/ChurchConnections.Prototype
```

Then open <http://localhost:5210/care-list>.

## Care lists: the Team chooser

`/care-list` with no `team` parameter is the Team chooser (`Components/Pages/CareListTeams.razor`, rendered by the host `Pages/CareList.razor`): one large card per Team the signed-in Person coordinates or is a Caregiver on, with counts of Needs, Overdue, Due soon and Current, how many due rows have no one going, and when the Team next meets (invented), then a quieter "Other Teams" group. Most attention first. Counts come from `CareListSession.Counts(team)`, so they follow what was done in the session. The chooser has no variants. `/care-list?team=elders|we-care|pastor` is that Team's Care list.

## Printing

Printing is its own page, the Care sheet, at `/care-sheet?team=...` (`Components/Pages/CareSheet.razor` with `Components/Layout/PrintLayout.razor`), not a print stylesheet on the Care list.

## Settings the prototype uses

`Data/PrototypeSettings.cs`, per browser session, set on the Settings page:

- **Timeline length** (`TimelineMonths`: 6, 12, 18 or 24 months; default 12). How far back every timeline looks: `TimelineChart` (Person page, Timelines, where it is the default span), variant D's lanes, and `CareListRow.History`.
- **Prototype only: pad every Care list to** (`StressRows`: off, 25, 50 or 100). `CareListSession` adds invented rows after a Team's real ones until the list has that many. Invented names, ids from 100000 up (`Data/InventedPeople.cs`; `PrototypeData.PersonById` and `HouseholdById` resolve them, `FindPerson` does not), a spread of states, Rules, Circumstances, Suggestions and History. They act like real rows. Their `Href` opens the Person page of a real row of the same Team and Rule, as a stand-in. Changing the setting regenerates them.

## Care list variants

`/care-list?team=...` accepts `?variant=` (case-insensitive). The default is C.

| Key | Name |
| --- | --- |
| A | One list |
| B | By Caregiver |
| C | One at a time |
| D | Gaps you can see |

The chosen variant survives navigation, Team switching and reload: links do not carry the parameter, and the app adds it back to the address. In Development a black pill at the bottom (top-right under 700px wide) cycles the variants; the left and right arrow keys do the same when no text field is focused. On a page with no variants (including the Team chooser) the pill says so and links to a Care list. Variants and each page's default are registered in `Components/Prototype/PageVariants.cs`.

## Writing a Care list variant

**Files a variant owns:** `Components/Pages/CareListVariants/CareList{X}.razor` and `CareList{X}.razor.css`. Change nothing else.

**Its one parameter:** `[Parameter, EditorRequired] public Team Team { get; set; }`. The host `Pages/CareList.razor` reads `?team=` (`elders`, `we-care`, `pastor`: `Team.Key`), sets the page title and renders the variant; with no `team` it renders the Team chooser instead. Nothing else lives in the host: the variant owns the whole page inside its own `<div class="page">`, including the `h1` and any way to switch Team. Switch Team with a plain link to `/care-list?team=...`.

**Acting on rows:** `@inject CareListSession Session` (`Data/CareListSession.cs`): a per-circuit, in-memory copy of each Team's rows, lost on reload.

- `Rows(team)`: the rows, ordered Needs, Overdue by Lateness, Due soon, Current.
- `Caregivers(team)`: `CaregiverLoad(Caregiver, Assigned, Suggested)` with `Total`, in the Team's order.
- `Counts(team)`: `TeamCounts(Needs, Overdue, DueSoon, Current, NotAssigned)` with `Total`. `NotAssigned` is Need, Overdue and Due soon rows with no `AssignedId`.
- `Assign(row, caregiverId)`, `AcceptSuggestion(row)`, `Unassign(row)`, `MarkLogged(row)` (a completed Connection today by the row's Caregiver; the row becomes Current, a Need closes), `Reset()`.
- `event Action? Changed`: subscribe in `OnInitialized`, reload rows and `InvokeAsync(StateHasChanged)`, unsubscribe in `Dispose`. Also raised when either prototype setting changes.

**A row (`CareListRow`):** `Id`, `Team`, `PersonId`, `Person`, `IsHousehold`, `Household`, `Who`, `Href` (`/people/{id}`), `VisiteeIds`; `Rule`, `RuleName`, `RuleSentence`, `IsNeed`, `NeedText`, `NeedRaised`; `State` (`CareState`), `StateWord` (Need, Overdue, Due soon, Current), `Rank` (0 to 3), `Lateness` (a proportion of the Interval), `LatenessText` ("3 weeks late", "due in 12 days"), `Due`, `DaysToDue`, `LoggedToday`; `Circumstances`; `LastDate`, `LastCaregiver`; `Assigned`/`AssignedId`, `Suggested`/`SuggestedId`, `SuggestionReason`, `IsStanding`, `StandingCaregiverId` (the Elder); `History`: every `Connection` with the Visitees within the Timeline length setting, newest first (`Date`, `Kind`, `Outcome`, `CaregiverId`, `TeamKey`); a fresh list on each read, so add with `AddConnection`. `IsInvented` marks padding rows. Elders rows are Households under Standing assignments; We Care rows are Persons.

**Shared components** (`Components/Shared/`): `CareListRowItem` (variant A's row, acting through the session), `StateChip` (shape and word for a state; `StateChip.TextClass(state)` for text), `Icon`, `TimelineChart`, `MoodFace`, `MoodFaces`, `ConnectionDetail`. `PrototypeData` has the rest (`PersonById`, `Date`, `Span`, `CircumstanceTypes` for Sensitive, `Uncovered`, `Period`). Global classes in `wwwroot/app.css`: `page`, `page-title`, `card`, `btn btn-primary|btn-secondary|btn-quiet`, `chip chip-*`, `text-*`, `muted`, `small`, `visually-hidden`. Colors, type and spacing only from `wwwroot/theme.css` variables.

## Where things are

- `ChurchConnections.Prototype/Components/Pages/`: the eight pages. They render only their own content.
- `ChurchConnections.Prototype/Components/Pages/CareListVariants/`: one file pair per Care list variant.
- `ChurchConnections.Prototype/Components/Shells/ShellD.razor`: the navigation.
- `ChurchConnections.Prototype/Components/Prototype/`: the variant registry, the remembered choice and the switcher.
- `ChurchConnections.Prototype/Components/Navigation/NavItem.cs`: the navigation areas, in site-map order.
- `ChurchConnections.Prototype/Data/PrototypeData.cs`: the invented data. `Data/CareListSession.cs`: the mutable Care list. `Data/PrototypeSettings.cs`: the two settings. `Data/InventedPeople.cs`: names for padding rows.
- `ChurchConnections.Prototype/wwwroot/theme.css`: a copy of `docs/design/theme.css`.
