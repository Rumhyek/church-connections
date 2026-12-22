# Architecture

How Church Connections is built. What it does is in [concept.md](concept.md); the pages are in [workflows.md](workflows.md); the code conventions are in [coding-standards.md](coding-standards.md). The decisions behind this document are ADRs [0007](adr/0007-blazor-postgresql-azure.md), [0008](adr/0008-church-scoping-and-states-computed-on-read.md) and [0009](adr/0009-normalized-data-conventions.md).

## Stack

| Concern | Choice |
| --- | --- |
| Framework | Blazor Web App on .NET 10 (long-term support) |
| Rendering | Server-rendered pages by default. Interactive components run as Interactive Server today and are structured to move to WebAssembly. |
| Styling | Plain CSS: Blazor CSS isolation per component, plus shared CSS variables for color, spacing and type. No Tailwind. No component library. |
| Drawing | The Timeline and the faces are SVG. |
| Database | PostgreSQL, through Entity Framework Core with migrations |
| Sign-in | ASP.NET Core Identity. No passwords. Invitation by an Admin, then a short emailed code. Long-lived device sessions. Passkeys may be added. |
| Email | A transactional email service, for sign-in codes and invitations only. Provider not yet chosen. |
| Hosting | Azure App Service and Azure Database for PostgreSQL, with automatic backups |
| Delivery | GitHub Actions |
| Connectivity | Online only. No offline logging. |

## Solution

Five projects.

| Project | Holds | May reference |
| --- | --- | --- |
| `Abstractions` | `I...Service` interfaces, the records they exchange, enums. No logic. | Nothing |
| `Domain` | Entities, the EF Core context and migrations, `I...Processor` interfaces and their implementations, the implementations of the `I...Service` interfaces, the rules module. | `Abstractions` |
| `Web.Client` | Every interactive component and its CSS. | `Abstractions` |
| `Web` | The host: server-rendered pages, layout, Identity, HTTP endpoints, composition of everything. | `Domain`, `Abstractions`, `Web.Client` |
| `Tests` | Automated tests. | All |

The four projects live in `src/` and the Tests project in `tests/`, all named `ChurchConnections.` plus the project name, and are listed in `ChurchConnections.slnx`. `Directory.Build.props` holds the settings they share, including the XML documentation report.

Inside each project, folders are by feature, following the site map: `Home`, `MyVisits`, `CareList`, `Households`, `CareSheet`, `People`, `PersonPage` (`Person` in `Abstractions`), `LogConnection`, `Timelines`, `Insights`, `Settings`, `Import`. `Domain` also has `Data` (what is shared: the context, scoping, `ChurchDay`), `RulesModule` and `Development` (the invented dataset and the host's database commands); `Abstractions` has `Shell`. `Web.Client/Shell` also holds the words and addresses every page shares: `AppAddress` (every address of the application), `DayWords` (a span of days and a due date) and `DateWords` (a date in full, short, or as a month and year).

### Services and Processors

- An **`I...Service`** is the way anything outside `Domain` asks `Domain` to do something. It is declared in `Abstractions` and implemented in `Domain`.
- An **`I...Processor`** is a unit of work used only inside `Domain`. It is declared and implemented in `Domain`. Services are composed from Processors.

Naming is in [coding-standards.md](coding-standards.md).

### Planning for WebAssembly

The principle throughout: shape the code for the more complex option, and build the straightforward one until the complex one is needed.

Interactive components live in `Web.Client` and reach data only through `I...Service` interfaces from `Abstractions`. They never touch the EF Core context, `Domain`, or anything server-only.

- **Today:** the components run as Interactive Server, and the `I...Service` they receive is the `Domain` implementation, called in process.
- **Later:** a component can be switched to WebAssembly or Auto. `Web.Client` then supplies an implementation of the same `I...Service` that calls an HTTP endpoint in `Web`, and that endpoint calls the `Domain` implementation.

Two rules keep that switch cheap:

1. Everything an `I...Service` takes or returns is a plain serializable record declared in `Abstractions`. Entities never cross the boundary.
2. Authorization and field visibility are enforced inside `Domain`, behind the Service. A component hiding something is never the control.

## Data

Conventions, in full in [ADR 0009](adr/0009-normalized-data-conventions.md):

- The schema is normalized. Lookup tables, join tables, foreign keys.
- Everything a church configures is a table: Kind, Reason, Membership status, Circumstance type, Team, Mood anchor.
- Every many-to-many is a join table: a Connection's Visitees; a Rule's accepted Kinds, accepted Reasons, covered statuses and covered Circumstance types.
- Lists fixed by the design (Outcome, Continuity, Unit) are enums in code, each mirrored by a seeded lookup table that columns reference by foreign key. A test keeps each enum and its table in step.
- Custom fields are a definition table and a value table.
- A JSON column is allowed where it is the logical shape of the data or where performance requires it. Say why in a comment on the property.
- Nothing referenced by history is erased. It carries `IsDeleted`.
- A single generic audit table records changes to Connections, Circumstances, Assignments and Rules, written when EF Core saves.

### Working with the database

- **Where things live.** Entities, `ChurchConnectionsContext`, its configuration (the `ChurchConnectionsContext.*.cs` partial files) and the migrations are in `Domain`, in the feature folders (`People`, `Settings`, `LogConnection`, `CareList`, `Insights`, `Import`) and `Data` for what is shared. Entities never leave `Domain`. The enums are in `Abstractions`.
- **Church scoping and `IsDeleted` are automatic.** An entity that implements `IChurchScoped` is filtered to the current church and has its church ID set on insert; saving a row for another church throws `ChurchScopeException`. An entity that implements `ISoftDeletable` hides deleted rows. Lift the deleted filter for a read that shows history with `IncludingDeleted()`: it lifts it for the whole query, so also test `!IsDeleted` on the root. Lift the church filter only with `AcrossChurches("why")`, and add a test.
- **The context.** A Service creates one per operation from `IDbContextFactory<ChurchConnectionsContext>`. It reads the church and Login from `IGetCurrentChurchAndLoginProcessor` (declared in `Abstractions`, implemented by the host from the sign-in session; tests use `FixedChurchAndLoginProcessor`). Code that must act for another church, such as creating one, uses `ChurchConnectionsContext.ForChurch`.
- **Audit.** An entity that implements `IAuditedRecord` is audited when the context saves, and its join rows, which implement `IAuditedJoinRow`, are audited as changes to it. Nothing calls the audit table directly.
- **Adding an enum that is stored.** Declare it in `Abstractions`, register it in `LookupEnums`, give the column a foreign key with `StoresEnum`, and add a migration. A test fails for an enum that is in neither `LookupEnums` nor the test's list of enums that are never stored.
- **Adding a migration.** `dotnet ef migrations add <Name> --project src/ChurchConnections.Domain --output-dir Migrations` (the tool is in `.config/dotnet-tools.json`; run `dotnet tool restore` once). The `Initial` migration also runs `DatabaseConstraints.Up` for the constraints the model cannot express; keep that call if it is ever re-scaffolded. A test fails while the model has changes no migration covers.
- **Creating the database.** `dotnet run --project src/ChurchConnections.Web -- migrate` applies migrations (set `ConnectionStrings:ChurchConnections`; development uses a local PostgreSQL, see `appsettings.Development.json`). `-- load-invented-church` then loads the invented dataset, in development only. Migrations are never applied when the application starts.

### Church scoping

Every table holding a church's data has a church ID. The EF Core context applies a global query filter on it, so no query can return another church's rows. All churches share one database.

### States are computed, not stored

Whether a Person or Household is Current, Due soon or Overdue under a Rule is computed when it is asked for, from the Rules and the completed Connections. It is not stored.

The computation is the **rules module** in `Domain` (`src/ChurchConnections.Domain/RulesModule`): pure functions over data already loaded, with no database or UI code. Lateness, Uncovered detection and Suggestions live there too. It carries most of the automated tests.

A Service gets its states in two steps and never writes its own query for them: `ILoadCareSnapshotProcessor.LoadAsync` loads the church's data and Fine tuning values into a `CareSnapshot`, then it calls the module with the snapshot, the Fine tuning values and the day to treat as today. The entry points are `RuleCoverage` (who a Rule covers, Uncovered, the preview of a Rule change), `RuleStates` (states, Lateness, worst state, the Due soon window, counting Connections), `CareNeeds` (open Needs), `TeamCare` (a Team's rows in order, who is going, counts), `CareSuggestions`, `CircumstanceReviews` and `InsightsGroupings`.

## Sign-in and access

How a Service learns who is calling, and what it may do. Behaviour is in [concept.md](concept.md) section 9 and ADRs [0006](adr/0006-privacy-is-configured-per-field.md) and [0010](adr/0010-coordinator-is-a-team-position.md).

- **Who is calling.** The host implements `IGetCurrentChurchAndLoginProcessor` from the sign-in cookie, or from the circuit's authentication state inside an Interactive Server circuit. It carries only the church and the Login. Everything else (Role, permissions, the linked Person, the Teams they coordinate and are a Caregiver on) is read from the database at each call by `IGetCurrentAccessProcessor`, so a change in Settings applies at the next call with no new sign-in.
- **What a component may know.** `IGetCurrentUserService` returns a `CurrentUser`: Role name, `IsAdmin`, permissions, linked Person, Caregiver and coordinated Teams, and helpers such as `Has(Permission)` and `CanActForTeam(teamId)`. Use it to decide what to offer; it is for layout only.
- **Checking in a Service.** Every Service implementation starts with a question to `IAuthorizeActionProcessor`, through its `Require...` extension methods (`RequireChangeSettingsAsync`, `RequireActForTeamAsync`, `RequireLogConnectionAsync`, `RequireCorrectConnectionAsync`, `RequireChangeCircumstanceOrPreferenceAsync`, `RequireAsync(Permission)`). A refusal is always a `NotPermittedException`, including when there is no current Login; the host turns it into the "you may not do this" page. An Admin means the built-in Admin Role only.
- **Requiring a permission on a page.** Every page requires a signed-in Login, including the "not permitted" page. A page adds a permission with `@attribute [Authorize(Policy = Policies.SeeInsights)]` (one policy per `Permission`); only the sign-in pages and static assets are anonymous.
- **Behind the host's front end.** `Program.cs` trusts the `X-Forwarded-For`, `-Proto` and `-Host` headers of whatever proxy is in front (the known proxies and networks are cleared, because the Azure App Service front end has no fixed address), and sets the sign-in cookie to `Secure` everywhere except Development.
- **Privacy on the way out.** A read Service asks `IGetFieldAccessProcessor.GetAsync(FieldContext.Screen or Print)` for a `FieldAccessScope`, then `scope.For(personIds)` for each Person (for a Connection, its Visitees), and passes what it loaded through the `FieldAccess` it returns: `Reason`, `Circumstance`, `Mood`, `Note`, `CustomField`. `FieldAccess` is a pure step and is tested directly. `IGetFieldVisibilityService` answers the same question for layout.
  - A field the caller may not see comes back `null`; a Sensitive item without access comes back as `LabelledItem.Replacement`. A Care sheet Service always asks for `Print`.
  - `FieldAccess.Need` is the one rule for a Need's text: when its Reason is Sensitive and the caller may not see it, only the neutral label is shown, on every page that shows a Need.
  - `FieldAccess.MayNameCircumstanceType` is the one rule for offering or confirming a Sensitive Circumstance type.
- **Who is on a Team.** The Team Coordinator column needs the Persons on the Teams the Login coordinates. `IGetPersonIdsOnTeamsProcessor` answers it from the rules module's coverage and open-Need functions, so the privacy step itself stays pure.
- **Sign-in.** Anonymous Services `IRequestSignInCodeService` and `IVerifySignInCodeService`: a 6-digit code, hashed, single use, valid 10 minutes, with a lockout after repeated wrong codes. The durations and limits are `AccessOptions` (configuration section `Access`).
  - Every refusal to verify is the same `WrongCode`, whether the email has a Login, a code, or an expired one. An email with no Login is counted towards lockout in memory by `UnknownEmailAttempts` (a singleton, so it resets on restart), so the answer never says which emails have a Login.
  - The host signs the Login in with a persistent cookie for 90 days from the sign-in, and checks the cookie and any open circuit against the Login every minute, so removing a Login ends its sessions within that time.
- **Email.** `ISendEmailProcessor` is the only door out. `DevelopmentSendEmailProcessor` writes the code to the log and refuses to resolve in production, so until a real implementation is registered in `Program.cs` nobody can sign in to a deployed application.
- **Signing in during development.** Run `migrate` and `load-invented-church`, start the application, and sign in as `admin@example.org` (Admin) or `viewer@example.org` (Viewer). The code is in the application log.
- **The first Admin.** `dotnet run --project src/ChurchConnections.Web -- create-first-admin` with `Access:FirstAdminEmail` set creates the first church (named by `Access:FirstChurchName`) if there is none, and an Admin Login for that email if the church has no Login. It is a separate step beside `migrate` and never runs at application start.

## The pages

One section for each page, in the order of the site map in [workflows.md](workflows.md). Every page follows the layering above: an interactive component in `Web.Client` that reads through `I...Service` interfaces, with the numbers and sentences worked out in `Domain`.

### Home

- **One Service.** `IGetHomeService` (`Abstractions/Home`, implemented in `Domain/Home`, registered by `AddChurchConnectionsHome`) takes no arguments and returns one `HomeOverview`: the greeting, `ToSee` and `ToDecide`. It needs no permission beyond signing in. A part the user should not have is `null`, not empty: `ToSee` when the Login's Person is a Caregiver on no Team; `ToDecide` unless the Person coordinates a Team or the Role is Admin (position, never Role, decides it); `ToDecide.Import` unless the Role is Admin. `HomeView` (Web.Client, interactive, not prerendered) draws what it is given and makes no Role checks.
- **Nothing is worked out in the Service.** Rows, state, Lateness and who is going come from `TeamCare.Build`; Uncovered from `RuleCoverage.Uncovered`; "up for review" from `CircumstanceReviews.UpForReview` with the Fine tuning lead time.
  - `TeamCare` has two functions for Home: `NoOneGoing` (Need, Overdue and Due soon rows with no Assignment: the one definition behind the Team chooser's count and Home's) and `HouseholdsWithNoCaregiver` (a Standing Team's Households with no Caregiver, due or not, once each; a Household with only a Need is listed by that Need).
  - `TeamCare.Waiting` chooses between them by Team type, and the chooser and Home both use it, so their counts agree.
- **The user's own rows** are the rows they are going on (an Assignment, or a Standing assignment). A Current row on a Committee Team is also theirs when they made the Connection that made it Current, because a completed Connection ends the Assignment. Needs, Overdue and Due soon show the first five rows and a count of the rest per Team (`HomeOwnGroup.More`); "No one going" shows three.
- **Wording** is in `HomeWords` (Web.Client): day counts become sentences with `DayWords` (`Web.Client/Shell`, the one wording of a span of days and of a due date), and every address comes from `AppAddress` (`Web.Client/Shell`, the one class of the application's addresses, which reuses `LogLink` and `SettingsAddress`).
- **Refreshing.** `HomeView` subscribes to `ConnectionLoggedNotifier` and reads again after a Connection is saved in the Log dialog. Open and closed groups are page state; selecting a figure re-creates its group open and scrolls to it (`HomeView.razor.js`).

### The Care list pages

- **One address, two screens.** `/care-list` is the Team chooser. `/care-list?team=<id>` is that Team's screen, and the Team's type decides which: `CareListPage` (in `Web/CareList`) shows `CommitteeCareListMeeting` for a Committee Team and My visits for a Standing Team. Both screens share the address so the trail's "Care list" always returns to the chooser. A card's link comes from `CareListTeamCards.AddressOf`.
- **Services** (`Abstractions/CareList`, registered by `AddChurchConnectionsCareList`): `IGetCareListTeamsService` for the chooser, `IGetCareListService` for a Committee Team's agenda, `IMakeAssignmentService` and `IRemoveAssignmentService`. State, order, counts and Suggestions come from the rules module (`TeamCare`, `CareSuggestions`); the Services add names, the Timeline and words, and pass Reasons and Circumstances through field access.
- **Assignments** are ended, not erased: replacing or clearing sets `IsDeleted` on the old row. A completed Connection ends one on its own, which `TeamCare` works out on read. Making or clearing one needs the Team's Coordinator or an Admin, checked in the Service.
- **Meeting progress** (decided, skipped, position) is `AgendaWalk` and lives in the page. A page that reads the list again passes the keys it holds, so a row that a Connection made today has satisfied comes back marked "Logged today" instead of vanishing.
- **Logged** on a row is a link to `/log` carrying `person` or `household` and `rule` or `need`; the Log form owns saving. See `CareListWords.LogAddress`.

### My visits

- **One address.** A Standing Team's screen is `/care-list?team=<id>`, drawn by `MyVisitsScreen` (`Web.Client/MyVisits`); `?caregiver=<id>` opens it for one named Caregiver, which the Service honors only for the Team's Coordinator and Admins. Page, rows, the "Who to see next" summary and the collapsible Caregiver line are `MyVisitsScreen`, `MyVisitsRowItem`, `MyVisitsSummary` and `MyVisitsCaregiverLine`; the words are `MyVisitsWords`.
- **Service.** `IGetMyVisitsService` (`Abstractions/MyVisits`, implemented by `GetMyVisitsService` in `Domain/MyVisits`, registered by `AddChurchConnectionsMyVisits`) returns a `TeamVisits`: the main list, every other Caregiver in Team order, the rows no Caregiver holds yet, and what the user may do. It writes nothing. A page that reads again passes the keys it holds, so a Need that a Connection made today has closed comes back marked logged today.
- **Whose list a row is on** is the Standing assignment alone; the Team's type decides that a Team has lists, not its Rules' Continuity. The lists, their rank, counts and pace are `StandingVisits` in the rules module (built on `TeamCare`); row details come from the `DetailLoader` the Committee Care list uses, so a row reads the same on both.
- **Logging.** "Log a visit" links to `/log` with `LogLink` from a row's Rule or Need. "Visited today" calls `ILogConnectionService` from the component with the row's `MyVisitsQuickLog` (the Rule's first accepted Kind in the church's order, the Rule's first accepted Reason or else the first that is not Sensitive, and the Household's members as Visitees); the page then reads again. A Connection records the Team of the Rule or Need it was logged from.

### The Care sheet

- **Its own page.** `/care-sheet?team=<id>` (`Web/CareList/CareSheetPage`) uses `PrintLayout` instead of the app shell: no three-verb bar and no trail. `CareSheetDesk` (`Web.Client/CareSheet`) is the slim screen toolbar (Back, "Care sheet" and the Team's name, Print) over the sheet drawn as US Letter paper; in print only the sheet remains. Print is the browser's `window.print()`; there is no server-side PDF. The Print links in the Care list and My visits carry `data-enhance-nav="false"` so the page loads fresh with its own layout and `@page` rule.
- **Service.** `IGetCareSheetService` (`Abstractions/CareSheet`, implemented by `GetCareSheetService` in `Domain/CareSheet`, registered by `AddChurchConnectionsCareSheet`) returns `PrintedCareSheets`: the sheets, the summary lines of a Standing set, and the Kinds for the legend. The components draw what they are given: no filtering, no ordering.
  - The sheets are one for a Committee Team; for a Standing Team with more than one Caregiver, one per Caregiver in Team order, then a "No Caregiver yet" sheet only when a Need is held by nobody. Households nobody holds are a summary line, not a sheet.
  - Order, counts, who is going and Suggestions come from `TeamCare`, `StandingVisits` and `CareSuggestions`, so the entries equal those of the Care list and My visits for the same Team at the same moment.
- **Privacy.** The Service always reads for `FieldContext.Print` and passes through `FieldAccess`. A Sensitive Reason (a Need's, or one a Rule accepts) or Circumstance type (one a Rule covers) prints as the neutral label for every reader, whatever the Team Coordinator column says; if the field is not printable or not visible to the reader the Why is `null`, not the label. Timeline marks carry no Mood.
- **Words.** `CareSheetWording` (Domain) words lateness and short names; `CareSheetWords` (Web.Client) holds headings, group notes and dates. The sheet's CSS is in points and inches and uses plain black in print.

### Households

- **One address.** `/care-list/households?team=<id>` (`AppAddress.Households`) is hosted by `Web/CareList/HouseholdsPage`, which needs only a signed-in Login: the position on the Team decides, never the Role, so a Viewer or a custom Role that coordinates the Team may open it, and everyone else is refused by the Service (the host's "not permitted" page).
  - The page reads the Team once for the trail and the title, then draws `Web.Client/Households/HouseholdsScreen` (interactive, not prerendered): the overview, the four guided tasks (`GiveFlow`, `StepDownFlow`, `JoinFlow`, `MoveFlow`, in a `FlowFrame` that styles them all) and the folded `EveryHousehold` list. The name search is `PersonNameWords`, the rule `PersonNameSearch` applies in SQL.
  - The note after a flow, with Undo, is `HouseholdsNote` and lives only on the page.
- **Services** (`Abstractions/Households`, implemented in `Domain/Households`, registered by `AddChurchConnectionsHouseholds`). `IGetStandingAssignmentsService`, `IProposeStandingAssignmentsService` and `IChangeStandingAssignmentsService` all start with `RequireActForTeamAsync` and then load the Team through `ILoadStandingTeamProcessor`, which refuses a Team that is not Standing with `NotAStandingTeamException`. The Team type warning in Settings counts the kept assignments itself (`IPreviewTeamTypeChangeService`).
- **Nothing is worked out in a Service.** Which Households a Team's Rules cover, who holds each and when each was last visited are `StandingHouseholds.Read`; the Suggestion, giving out, stepping down, the even share and taking are `StandingPlans` (both in the rules module, pure, with the Team's order breaking every tie). A proposal saves nothing.
- **Changing.** `IChangeStandingAssignmentsService` takes changes that each say who the Household is expected to have now, so two people working at once cannot overwrite each other: it runs in a transaction holding a per-Team advisory lock, refuses the whole list with `NotAsExpected` when any Household differs, and with `NotOnTeam` for a Household the Rules do not cover or a Caregiver not on the Team. A replaced Standing assignment is ended (`IsDeleted`) and a new one begins, in two saves, because a filtered unique index allows one open row per Household per Team. It returns the changes that put everything back, which is Undo.
- **Type changes.** Changing a Team's type writes nothing to Standing assignments. A Standing Team reads them and a Committee Team never does, so they are kept while it is a Committee, restored when it is Standing again, and a Team made Standing for the first time reads every covered Household as having no Caregiver yet.
- **A Household has one Caregiver per Team** (the Team's Rules do not matter) and a single-Person Standing assignment is not part of this page. A Standing assignment held by someone no longer on the Team holds nothing: the Household reads as having no Caregiver yet, on the page, in the Care list and Home counts, My visits and the Care sheet, and the assignment is kept, so it returns if they are added to the Team again.

### The People page

- **Two Services, one directory.** `IGetPeopleListService` (the Households to show and the counts of the result) and `IGetPeopleFiltersService` (the numbers on the chips) are in `Abstractions/People`, registered by `AddChurchConnectionsPeople`. Both read `ILoadPeopleDirectoryProcessor`, which asks the rules module for every Person's worst state (`RuleStates.WorstStateByPerson`), Uncovered (`RuleCoverage.Uncovered`) and Up for review (`CircumstanceReviews.UpForReview`, using the church's Fine tuning lead time), and passes every Circumstance through `FieldAccess`. A chip's number is therefore the number of Persons the chip lists.
- **Open to every signed-in Role.** There is no permission to hold. Anything a Role may not see is absent or its neutral label. Flagged by Import is for the built-in Admin Role only: the filters Service returns no count for anyone else, and the list Service refuses a query that asks for it. A Circumstance type is offered as a filter by the Role alone (a Person being on a Team the caller coordinates changes the label on that row, not the chips), and asking for one that is not offered is refused.
- **Inactive Persons.** A Person whose Membership status does not count as active is not listed, counted or matched unless `IncludeInactive` is on. It widens the list and is not a filter, so it is not part of `PeopleListQuery.IsNarrowed`.
- **Name search.** `PersonNameSearch` is the one name search: every word of the text must be in the first or last name, in any case. The Log form's Visitee search (`IFindVisiteeService`) uses it too, so the two never disagree.
- **The page.** `Web/People/PeoplePage` reads `?q=` and `?filter=` (`uncovered`, `review` or `import`) and hosts the interactive `Web.Client/People/PeopleDirectoryPage`, which takes the two values up again whenever the address changes. The Look up search field and Home link to it this way.

### The Person page

- **Services** (`Abstractions/Person`, implemented in `Domain/PersonPage`, registered by `AddChurchConnectionsPersonPage`): `IGetPersonService` (the briefing and the record in one read, with field privacy applied), `IGetPersonTimelineService`, and the changes `IAddCircumstanceService`, `IEndCircumstanceService`, `IExtendCircumstanceService`, `IRaiseNeedService`, `ICloseNeedService`, `ISetPreferenceService`, `ISetMembershipStatusService`. Each change returns a `PersonEditOutcome`. States, review dates and open Needs come from the rules module.
- **Folder names.** The Domain folder and namespace are `PersonPage`, because a `Person` namespace would hide the `Person` entity there. Abstractions, Web and Web.Client use `Person`.
- **Wording** is in `PersonSentences` (Web.Client), including `LogAddress` (`/log?person=<id>`) and the one place the Directions address is built.

### Log a Connection

One form, `LogForm` in `Web.Client/LogConnection`, hosted by the Log page (`/log`) and by `LogDialog`, which the shell layout mounts once.

- **Linking to Log.** Build the address with `LogLink.Href(LogStart...)` (`ForPerson`, `ForRow`, `ForHouseholdRow`, `ForNeed`, `ForConnection`), which gives `/log?person=`, `household=`, `rule=`, `need=` or `connection=`. Link from a due row with its Rule or Need, so the pre-fill is exact. On a window of 900 px or wider a script in `LogDialog.razor.js` cancels the click on any link to `/log` and opens the platform's modal `<dialog>` over the page; on a narrow window, or when `/log` is opened by its address, the page shows.
- **Learning that a Connection was saved.** `ConnectionLoggedNotifier` (scoped) raises `ConnectionLogged` after a Connection is saved, changed or removed. An interactive page subscribes, reads its data again and keeps its place (the Committee Care list meeting calls its `RefreshAsync`). A server-rendered page that subscribes to nothing is refreshed in place when the dialog closes after a save.
- **Services.** `IGetLogConnectionFormService` (lists, pre-fill, the caller's due Persons), `IFindVisiteeService`, `ILogConnectionService`, `IChangeConnectionService`, `IRemoveConnectionService`, registered by `AddChurchConnectionsLogConnection`. The defaults, who may be logged for, the Team and whether Mood and a Note are kept are decided in `Domain/LogConnection`; the form only shows them.
- **Correcting.** The Connection detail view offers `LogLink.Href(LogStart.ForConnection(id))` for Change and `RemoveConnectionButton` for Remove, to a caller `CurrentUser` says may correct it.
- **Needs.** A Need has no stored state. A completed Connection logged from it closes it and a change that makes that Connection not completed, or removes it, reopens it, because the rules module reads the Need as open when no completed Connection names it. A Connection records its Rule (`Connection.RuleId`) as well as its Need, so a correction keeps the Team that came from them.

### The Timelines page

- **Services** (`Abstractions/Timelines`, implemented in `Domain/Timelines`, registered by `AddChurchConnectionsTimelines`): `IGetTimelineSetsService` (the Who chips and "another set" list with counts, the Kinds for the key, the set and span the page opens on), `IGetTimelinesService` (the rows for one set and span) and `IGetConnectionService` (one Connection in full for the Connection detail view). The first two need See Timelines; `IGetConnectionService` needs only a signed-in Login, because the Person page uses it too.
- **One resolver for sets.** `LoadTimelineSetResolverProcessor` loads a `TimelineSetResolver` that turns a `TimelineSet` into a heading and Persons, using the rules module's `TimelineSetMembers` (a Team's covered Persons and the members of its covered Households, a Caregiver's Standing assignments, a Household, who has a Circumstance type in force today, Everyone with an active Membership status). Counts and rows both come from it, so a chip's count is the number of rows. A Circumstance type set holds only the Persons whose Circumstance the caller may read by name, and a type the caller may not name resolves to nothing.
- **Privacy is per row.** The Mood flag on a mark and the label of a band are decided for that row's Person through `FieldAccess`. `ConnectionCard` is decided for all of the Connection's Visitees together: Mood and the Reason show when any Visitee is on a Team the caller coordinates and the Team Coordinator column allows it.
- **Who may Change or Remove** is `IAuthorizeActionProcessor.MayCorrectConnectionAsync`, the same question the Change and Remove Services ask, and `ConnectionCard.MayCorrect` is its answer.
- **Order and the quiet chip** are worked out in the page over the rows already loaded, by the pure functions in `Web.Client/Timelines/TimelinePlanner` (quiet, the three orders, the result line, Last in words, month cells, band placement). The Service orders nothing beyond last name, first name.
- **The Connection detail view** is `Web.Client/Timelines/ConnectionDetail`: it takes a Connection identifier and a close callback, reads the Connection itself, reads again on `ConnectionLoggedNotifier.ConnectionLogged`, and offers Change (`LogLink.Href(LogStart.ForConnection)`) and `RemoveConnectionButton` only when `MayCorrect`. The Timelines page and the Person page both use it.
- **Marks and shapes.** Each mark of `TimelineChart` is a 25 px badge inside an invisible 48 px hit area (design.md Baseline 3). A state is drawn by `StateShape` in `Web.Client/Shared` (filled circle, half circle, open ring), which `StateChip`, the Care list, the People filters, the Person briefing and the Care sheet's marks all use.

### Insights

- **Services** (`Abstractions/Insights`, implemented in `Domain/Insights`, registered by `AddChurchConnectionsInsights`): `IGetInsightsRulesService` (the Rules in use, in Team order, for the chooser), `IGetRuleInsightsService` (one `RuleInsights` for a Rule) and `IRecordCoverageCountsService`. The first two require See Insights in Domain and return `null` or nothing for another church's or a retired Rule. No record in the feature carries a Caregiver or a Person, so the page cannot name one.
- **Who counts.** `InsightsEntries` takes the Persons or Households the Rule covers today and, for each, the Connections the rules module counts (`RuleStates.CountingConnections`) that have both Mood faces and fall inside the Timeline length. A Connection counts once. Its Continuity group is `InsightsGroupings.ExperiencedContinuityOf` as of its own date; its Interval group is `InsightsGroupings.LateBands`. `InsightsGroupings.MeetsMinimum` applies the Fine tuning minimum: below it a group has a count and no Lift and no trend. With fewer Connections than the window, Continuity is judged on those there are.
- **Sentences** are composed in `InsightsSentences`, in Domain, so the Service tests cover them. The thresholds in them (0.15 faces, 0.3 faces, 3 points) are fixed in code.
- **Coverage** is read only from `RuleCoverageCount` and `UncoveredCount`. `RecordCoverageCountsService` writes them: it opens a context for the named church with no Login, writes this month's rows in one transaction, and writes nothing when the church already has this month's Uncovered row. The host's `RecordCoverageCountsJob` (a `BackgroundService`) calls `RecordForEveryChurchAsync` a minute after start and every six hours, so the first look in a month counts it.
- **The page.** `Web/Insights/InsightsPage` (`?rule=<id>` opens on a Rule) hosts the interactive `Web.Client/Insights/InsightsView`, made of `InsightsLiftChart`, `InsightsTrendChart`, `InsightsCoveragePercent`, `InsightsCoverageUncovered` and `InsightsHowToRead`, all SVG over CSS isolation. The card sits beside the charts from `Breakpoints.InsightsCardBesideMinWidth`. The link to the Rule in Settings is `SettingsAddress.ForRule` and shows only when `CurrentUser.CanSeeSettings`.

### Settings

The Settings page is a frame (`Web.Client/Settings/SettingsFrame.razor`) that lists the nine sections and draws the chosen one. It knows nothing of any section.

- **Adding a section's page.** Write the section as a component in `Web.Client/Settings` that starts with `<SettingsHeading Title="..." />`, then replace that section's `null` in `SettingsSections.cs` with `typeof(YourSection)`. The component takes no parameters; it reads the cascaded `SettingsFrameContext` (`ReportChangeAsync` shows the confirmation and refreshes the list's summary lines; `RuleKey` is the address's `rule` value). `SettingsCallout` draws warnings and hints.
- **Adding a section's summary line.** Write an `IGetSettingsSectionSummaryProcessor` for the section (see `GetRulesSectionSummaryProcessor`) and register it in `AddChurchConnectionsSettings`, with the section's Services. `IGetSettingsSummaryService` collects the lines; a section with none shows no line.
- **Addresses.** `SettingsAddress` makes them: `/settings?section=rules&rule=2`. Moving between them loads the page afresh, so a confirmation that must survive is passed with `ReportChangeAsync(text, carryToNextPage: true)`.
- **Rules.** The Rule Services (`IGetRulesService`, `IGetRuleService`, `IGetRuleChoicesService`, `IPreviewRuleService`, `ISaveRuleService`, `IRetireRuleService`, `IRestoreRuleService`) read through `ILoadRuleWorldProcessor`, which wraps the rules module's snapshot. A Rule's sentence is composed only in `RuleSentences`, from the lookups `RuleLookupsLoader` reads, so the Care list's tooltip and Settings read alike. Every Settings Service starts with `RequireChangeSettingsAsync`.
- **Teams, Lists, Mood, Timeline length and Privacy.** Each is a component in `Web.Client/Settings` (`TeamsSection`, `ListsSection`, `MoodSection`, `TimelineLengthSection`, `PrivacySection`) over its own Services, all Admin only and registered in `AddChurchConnectionsSettings`. Teams and Lists are read first and edited one at a time on a copy; the others save the section at once or with one Save.
  - **Teams.** `ISaveTeamService` is the only place a Coordinator is set: the Coordinator must be one of the Caregivers, and the first Caregiver of a Team with none becomes it. A removed Caregiver is set aside (`IsDeleted`) and comes back when added again. A Team is audited. Changing a Team's type changes that one value and deletes no Standing assignment; `IPreviewTeamTypeChangeService` says what it touches.
  - **Lists.** `IConfiguredWord` is what Kind, Reason, Membership status and Circumstance type share, and `WordListSaver` saves any of the four as one change: rename by identifier, add, and remove only a word `ListWordUses` finds in no use. A new Kind needs a picture and color from `KindPicture` and `KindColor`; a Kind's mark is chosen on adding only. Two seeded rows carry a stable flag so a rename never breaks the code that needs them: `Kind.IsDefault` (the Kind the Log form starts with, and the one a visit-only Rule is worded for) and `MembershipStatus.IsInNewRule` (the statuses a new Rule starts with).
  - **Timeline length.** `IGetTimelineLengthService` answers any signed-in Login, because every Timeline reads it. Every Service that draws a Timeline (Care list, My visits, Care sheet, Person page, Timelines, Insights) reads the length through it and nowhere else.
  - **Privacy.** `GetPrivacySettingsService` returns the Roles that have not been removed as columns (the Admin first, then Viewer, then custom Roles), a row for each built-in field and Custom field, and the Team Coordinator flag of each row beside them. Saving always keeps the Admin on every field. It records settings; `FieldAccess` enforces them.
- **Import fields.** The standard fields an Import can write are `StandardImportField` (Source system person ID, first and last name, phone, email, birth date, Household key, name and address, Membership status). `ImportPlanner` is the one place a row is read; a birth date is read by `TryReadBirthDate`, and a row whose birth date is not a date in the past is unusable. The Source system is master for every one of them, so a blank cell clears the value.
- **Logins and Roles.** `LoginsAndRolesSection` reads everything through `IGetLoginsAndRolesService` (Logins, Roles with their sentence and Login count, and the permissions a custom Role may be given: See Care lists, See Timelines, See Insights, never Change Settings). A Role's sentence is composed only in `RoleDefinitions`.
  - Changes go through `IInviteLoginService`, `IChangeLoginRoleService`, `IRemoveLoginService`, `ILinkLoginToPersonService` (with `IFindPersonToLinkService` for its search), `IAddRoleService` and `IRemoveRoleService`. A refusal is an outcome the page words (`LoginsAndRolesWords`), not an exception.
  - The last-Admin rule lives in `LoginAdministration`: changing or removing a Login runs in a transaction holding a per-church PostgreSQL advisory lock, so two Admins acting at once cannot both succeed. An unused invitation to the Admin Role does not count as another Admin: only an Admin who has signed in does.
  - A Role name is unique among Roles not removed, and a Person has at most one Login not removed (both filtered unique indexes).
- **Fine tuning.** `FineTuningSection` shows six entries (`FineTuningKeys`) read first and edited one at a time in `FineTuningForm`. `IGetFineTuningService`, `IPreviewFineTuningChangeService` and `ISaveFineTuningService` (all Admin only) share `FineTuningDefinitions`, the one place the six sentences, numbers, limits and their range and default texts are composed; the numbers are the `Church.FineTuning` columns (`FineTuningValues`, `FineTuningLimits`).
  - A Service that calls the rules module gets the values from `ILoadCareSnapshotProcessor`, or alone from `IGetFineTuningValuesProcessor`, and passes them in.
  - The effect lines ("With this, 6 more Households would show as Due soon today") are `FineTuningEffects`, which runs the rules module with the saved and the proposed values over the same snapshot; only Due soon and Circumstance review have one. The Continuity window is shown and fixed at 3.
  - A save is written to the audit table because `Church` is an `IAuditedRecord` (its creation is not).

#### Import

The Import section (`Web.Client/Settings/ImportSection.razor`) is four steps over six Services in `Abstractions/Import`, implemented in `Domain/Import` (ADR 0004).

- **The flow.** `IReadImportFileService` parses the CSV (`ImportCsv`), applies the remembered `ImportColumnMapping` rows (or the guesses in `StarterImportMapping`, whose column names are placeholders until a real export has been read outside the repository) and holds the file; `IPreviewImportService` and `IConfirmImportService` both call `ImportPlanner.PlanAsync`, so the preview and the Import cannot disagree. The planner changes tracked entities and never saves; Preview drops its context, Confirm adds the `ImportRun`, flags and mapping and saves once, which is one transaction. `IAbandonImportService` discards a held file.
- **The held file** is in memory only (`HoldPendingImportProcessor`, a singleton), keyed by a random identifier and the church, dropped when confirmed or abandoned and after 30 minutes, and never written to the database or a log. It is lost on a restart, and with more than one server it would need a shared store.
- **Matching** is on `Person.SourcePersonId` within the church's first Source system, and nothing else. A row with no ID, with an ID another row carries, or with no name is unusable and blocks Confirm. A column mapped to no field, or one the app has not seen, is remembered as "do not bring in" (both mapping targets empty), so it is not offered as new again. With no household ID column a new Person gets a Household of their own; Persons are never grouped by name or address.
- **Flags.** A Person absent from the file gets one open `ImportFlag` (`NoLongerInSourceSystem`), which a later Import that still misses them re-raises under itself, so Home's "flagged by the last Import" is everyone still missing. A flag is cleared (`ClearedAt`) when the Person is in a later file, or when an Admin sets their Membership status (`SetMembershipStatusService`).
- **Membership status text** lands through `ImportMembershipStatusValue` (text to Membership status by foreign key, so renaming the status does not break it). A text matching a status name, or one the Admin chose in the preview, is remembered there; a text that lands nowhere is listed in the preview and blocks Confirm until chosen.
- **Age and reminder.** `ImportAge` is the one place that says whether the reminder is due (`days > Church.ImportReminderDays`; no Import yet counts as due). `IGetImportStatusService` gives Home and the Settings list the age and flagged count, and nothing to a caller who is not an Admin.

## Privacy in the code

- Field visibility and the print flag are applied where data is read, inside `Domain`, so every page, Timeline and Care sheet gets the same answer.
- A Sensitive Reason or Circumstance is replaced by its neutral label before it leaves `Domain`.
- No real person's details in code, tests, seed data, fixtures or screenshots. The repository is public.

## Tests

- Tests go through two seams (below). The rules module carries most of them, written with the `Scenario` builder; the rest call the `I...Service` interfaces over a real PostgreSQL, which also covers the church filter, the audit table and Import matching.
- Import tests use invented CSV files.
- Tests are written with xUnit. Tests that need a database start PostgreSQL in a container for the test run. A test class derives from `DatabaseTest` (in `tests/ChurchConnections.Tests/Data`): the container starts once per run, each test gets its own database copied from a template in a fraction of a second, `NewChurchAsync()` makes a small invented church with its default configuration and an Admin Login, and a test that needs a realistic directory overrides `Template` with `DatabaseTemplate.InventedChurch`. A Service test creates the real Service over `Database.Options` and checks what it returns.
- Tests go through two seams: the `I...Service` interfaces with the real `Domain` implementation, and the rules module. There are no automated component, page or browser tests; pages are checked by eye. A new behaviour gets a test at a seam; do not test a Processor or a private helper to reach it.
- **The exceptions, and why each stays.** These are tested directly because nothing a Service exposes reaches them, or because the thing tested is a rule about the repository and not about behaviour:
  - Entry points the host calls and no Service wraps: `IValidateLoginSessionProcessor` (the cookie check), `ICreateFirstAdminProcessor` and `CreateChurchWithDefaultsProcessor` (first run), `LoadInventedChurchProcessor` and `DatabaseCommands` (the host's `migrate`, `create-first-admin` and `load-invented-church` commands, including that the last refuses outside Development), and `ISendEmailProcessor`'s choice of implementation by environment.
  - `IAuthorizeActionProcessor`: the one table of ADR 0010 that every Service asks. It is tested once there for every kind of caller; each Service has its own refusal test.
  - `ILoadCareSnapshotProcessor`: it turns the database into the rules module's input, and a mistake there passes every rules-module test and changes every Service. It is tested for what it loads and leaves out (another church, deleted rows, deleted Persons kept for history).
  - Pure functions with no database: `FieldAccess` (the privacy step), and `Web.Client/Timelines/TimelinePlanner` and the other planners the pages use to order and place what a Service already returned.
  - Repository rules: the project references, `theme.css` equal to the design's, the breakpoints, and the return address's constants. They scan files and read no behaviour.

## Delivery

- Every push and pull request: build and run the tests.
- Publishing a GitHub release: deploy that release to Azure.
- Migrations are applied as an explicit step in the release pipeline, never when the app starts.
- One environment. A staging environment is added when there is a second maintainer or a second church.
- `main` will become a protected branch.

## Prototype

Before the real application, a clickable prototype of the whole site is built for the congregation's leaders to react to.

- It lives on a throwaway branch named `prototype`, never on `main`. The branch is kept as the record of what was tried; it is not merged.
- On that branch it is a single Blazor project in `prototype/`, started with one command: `dotnet run --project prototype/ChurchConnections.Prototype`.
- It uses the same plain-CSS approach, starting from the theme in [design.md](design.md) and [design/theme.css](design/theme.css).
- Invented data held in memory. No database, no sign-in.
- Where a screen is an open question, it is built as several structurally different variants on one route, chosen with a `?variant=` query parameter and a floating switcher.
- It is exempt from [coding-standards.md](coding-standards.md): no tests, no documentation comments, no Services or Processors.
- What reaches `main` is the decision, written into these docs, and later a proper rewrite of the winning design. Prototype code is not copied across as it stands.

## Not yet decided

- The transactional email provider. The leaning is Azure Communication Services Email, because everything else is on Azure and sign-in links are the only mail the app sends. Its current pricing and limits have not been checked; check them before this is settled.
- Azure service tiers and their cost. These wait until the first deploy is being built; check current prices then.
