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

Inside each project, folders are by feature, following the site map: `CareList`, `People`, `Person`, `LogConnection`, `Timelines`, `Insights`, `Settings`, `Import`.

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

### Church scoping

Every table holding a church's data has a church ID. The EF Core context applies a global query filter on it, so no query can return another church's rows. All churches share one database.

### States are computed, not stored

Whether a Person or Household is Current, Due soon or Overdue under a Rule is computed when it is asked for, from the Rules and the completed Connections. It is not stored.

The computation is the **rules module** in `Domain`: pure functions over data already loaded, with no database or UI code. Lateness, Uncovered detection and Suggestions live there too. It carries most of the automated tests.

## Privacy in the code

- Field visibility and the print flag are applied where data is read, inside `Domain`, so every page, Timeline and Care sheet gets the same answer.
- A Sensitive Reason or Circumstance is replaced by its neutral label before it leaves `Domain`.
- No real person's details in code, tests, seed data, fixtures or screenshots. The repository is public.

## Tests

- Most tests are against the rules module and the Processors.
- A smaller set runs against a real PostgreSQL: the church filter, the audit table, and Import matching.
- Import tests use invented CSV files.
- Tests are written with xUnit. Tests that need a database start PostgreSQL in a container for the test run.
- Tests go through two seams: the `I...Service` interfaces with the real `Domain` implementation, and the rules module. There are no automated component, page or browser tests; pages are checked by eye.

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
