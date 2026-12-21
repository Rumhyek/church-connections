# 7. Blazor Web App, plain CSS, PostgreSQL, Azure

Date: 2026-12-20
Status: Accepted

## Context

One developer, experienced in .NET and Blazor, builds and maintains the application for a handful of users in one congregation. The pages must load quickly on a phone, print cleanly, and be simple enough for someone who has never used a computer. The data is pastoral and should not sit on a server someone has to patch by hand. The developer does not want Tailwind.

## Decision

- **Blazor Web App on .NET 10.** Pages are server-rendered by default. Interactive components run as Interactive Server.
- **WebAssembly is planned for, not used.** Interactive components live in a `Web.Client` project and reach data only through `I...Service` interfaces declared in an `Abstractions` project, so a component can later run in WebAssembly by supplying an HTTP implementation of the same interface.
- **Five projects:** `Abstractions`, `Domain`, `Web`, `Web.Client`, `Tests`. Folders by feature.
- **Plain CSS:** Blazor CSS isolation and shared CSS variables. No Tailwind, no component library. The Timeline and the faces are SVG.
- **PostgreSQL** through Entity Framework Core.
- **ASP.NET Core Identity** with no passwords: invitation by an Admin, then an emailed code, with long-lived device sessions.
- **Azure:** App Service and Azure Database for PostgreSQL with automatic backups.
- **Online only.** No offline logging.
- **Delivery:** GitHub Actions tests every push and deploys when a release is published. Migrations are an explicit pipeline step.

## Consequences

- Interactive Server components reconnect after a phone sleeps. Accepted while few people log from phones; moving those components to WebAssembly is the remedy the structure allows for.
- Keeping interactive components behind Service interfaces costs some indirection now.
- No component library means building forms, dialogs and tables by hand. Reconsider only if Settings becomes a burden.
- A transactional email service is a required external dependency.
- Offline logging would be a large change. Revisit only if Caregivers log their own Connections and lose signal doing it.
