# Local development

How to get Church Connections running on your own machine: a database, some data, a first Admin, and a sign-in. Every command runs from the repository root and works the same in PowerShell and bash.

For how the code is organized, read [architecture.md](architecture.md). For how to write it, read [coding-standards.md](coding-standards.md).

## What you need

- **.NET 10 SDK.**
- **Docker Desktop**, running. It hosts the development database, and the tests start their own PostgreSQL in it. A local PostgreSQL 17 install on port 5432 also works for the database, with user `postgres` and password `postgres`, but the tests still need Docker.
- To add migrations only: run `dotnet tool restore` once, which installs `dotnet-ef` from `.config/dotnet-tools.json`.

## 1. Start PostgreSQL

```
docker run -d --name churchconnections-db -e POSTGRES_PASSWORD=postgres -p 5432:5432 -v churchconnections-data:/var/lib/postgresql/data postgres:17-alpine
```

That matches the connection string in `src/ChurchConnections.Web/appsettings.Development.json`:

```
Host=localhost;Port=5432;Database=churchconnections;Username=postgres;Password=postgres
```

The data lives in the `churchconnections-data` volume, so it survives restarts. After a reboot, run `docker start churchconnections-db`.

## 2. Create the database

```
dotnet run --project src/ChurchConnections.Web -- migrate
```

This creates the database if it does not exist and applies every migration not yet applied. It prints `The database is up to date.` when done.

The application never migrates on startup, so run this again whenever you pull new migrations.

## 3. Put data in it

There are two ways. Give each one **its own database**, because `create-first-admin` does nothing in a database that already has Logins.

### Option A: the invented church (best for exploring)

```
dotnet run --project src/ChurchConnections.Web -- load-invented-church
```

This loads a whole invented congregation. It has Households, Teams, Rules, Connections spread over the past months, Needs, Circumstances and an Import history, all placed around today's date. It also loads a small second church, used to check that one church never sees another's data.

You can sign in as:

| Email | Role | Church |
| --- | --- | --- |
| `admin@example.org` | Admin | The invented church |
| `viewer@example.org` | Viewer | The invented church |
| `second.admin@example.org` | Admin | The small second church |

Run it **once per database**. A second run does not replace the data: it adds another copy of both churches. To reload, start over (see below).

The command works only in the Development environment, which `dotnet run` uses by default through the launch profile.

### Option B: an empty church with your own first Admin

This is how a real deployment starts. It is the way to try a first run as a new church would see it.

First point this terminal at a separate database. In PowerShell:

```
$env:ConnectionStrings__ChurchConnections = "Host=localhost;Port=5432;Database=churchconnections_mine;Username=postgres;Password=postgres"
```

In bash:

```
export ConnectionStrings__ChurchConnections="Host=localhost;Port=5432;Database=churchconnections_mine;Username=postgres;Password=postgres"
```

Then create the database and the first Admin:

```
dotnet run --project src/ChurchConnections.Web -- migrate
dotnet run --project src/ChurchConnections.Web -- create-first-admin --Access:FirstAdminEmail=you@example.org "--Access:FirstChurchName=Grace Test Church"
```

`create-first-admin` does two things:

- If the database has no church yet, it creates one with its default configuration. The church is named by `Access:FirstChurchName`, which defaults to "My Church".
- If that church has no Login yet, it creates an Admin Login for `Access:FirstAdminEmail`.

It is safe to run again: once the church has a Login, it prints `Church 1 already has a Login, so nothing was created.` Without an email it prints `Nothing created: set Access:FirstAdminEmail ...` and exits with code 1.

Run the application from the same terminal (step 4), and it uses the same database. To go back to the default database, close the terminal, or clear the variable: `Remove-Item Env:ConnectionStrings__ChurchConnections` in PowerShell, or `unset ConnectionStrings__ChurchConnections` in bash.

Don't pass the connection string after `--` when running the application itself. Whatever comes first after `--` is read as a command name, such as `migrate`, and anything else is refused as an unknown command.

Use an `example.org` address, not a real one. No email is sent in development, so it does not need to exist. The repository is public, so keep real addresses out of anything you might commit or paste into an issue.

## 4. Run the application

```
dotnet run --project src/ChurchConnections.Web
```

Open <http://localhost:5069>. You are sent to the sign-in page.

For HTTPS, use `--launch-profile https` and open <https://localhost:7120>. Trust the development certificate once first, with `dotnet dev-certs https --trust`.

## 5. Sign in

1. Enter one of the emails above and press the button.
2. No email is sent in development. The code is written to the application's console instead:

   ```
   warn: ChurchConnections.Domain.Settings.DevelopmentSendEmailProcessor[0]
         Development email, not sent. Sign-in code for admin@example.org: 123456 (lasts 10 minutes).
   ```

3. Type the 6 digits on the code page.

How sign-in behaves:

- A code lasts 10 minutes.
- A new code can be asked for after a minute.
- Five wrong codes lock that Login for 15 minutes.
- A device stays signed in for 90 days.
- An email with no Login gets the same "check your email" page, so the page never reveals who has a Login. But no code appears in the log. If no code shows up, check the spelling of the address and that you are on the right database.

## 6. Invite more people

Signed in as an Admin, open **Settings › Logins and Roles** (`/settings?section=logins`). Invite an email address with a Role. The invitation is written to the console the same way a code is, and the new person then signs in with a code like anyone else.

Only Admins see Settings.

## Settings you can change

Set any value in one of three ways:

- **On the command line**, as `--Section:Key=value` after a command, for example `-- create-first-admin --Access:FirstAdminEmail=...`.
- **As an environment variable**, as `Section__Key` (two underscores).
- **In `appsettings.Development.json`**. Keep personal values out of the commit.

| Setting | What it is | Default |
| --- | --- | --- |
| `ConnectionStrings:ChurchConnections` | The database. | The local development database above. It must be set outside Development. |
| `Access:FirstAdminEmail` | The email `create-first-admin` uses. | None |
| `Access:FirstChurchName` | The church name `create-first-admin` uses if it creates the church. | `My Church` |
| `Access:SignInAddress` | The address the invitation email tells people to sign in at. | None. The invitation just says to open the application. |
| `Access:ApplicationName` | The name the emails use. | `Church Connections` |
| `Access:CodeLifetime` | How long a sign-in code works, as `hh:mm:ss`. | `00:10:00` |
| `Access:ResendWait` | How long before another code may be asked for. | `00:01:00` |
| `Access:MaxWrongCodes` | Wrong codes before sign-in locks. | `5` |
| `Access:LockoutLength` | How long sign-in stays locked. | `00:15:00` |
| `Access:SessionLifetime` | How long a device stays signed in, as `d.hh:mm:ss`. | `90.00:00:00` |
| `Access:SessionValidationInterval` | How often an open session is rechecked. Removing a Login ends its sessions within this time. | `00:01:00` |

The rest of a church's settings, such as Rules, Teams, Lists, Mood, Privacy, Import and Fine tuning, live in the database. You change them on the Settings page, not in configuration.

## Start over

Stop the application first, then drop the database and create it again:

```
docker exec churchconnections-db dropdb -U postgres --force churchconnections
dotnet run --project src/ChurchConnections.Web -- migrate
dotnet run --project src/ChurchConnections.Web -- load-invented-church
```

For the database from option B, use `churchconnections_mine` in place of `churchconnections`.

To remove everything, including the volume:

```
docker rm -f churchconnections-db
docker volume rm churchconnections-data
```

## Tests

```
dotnet test ChurchConnections.slnx
```

Docker must be running. The tests start their own `postgres:17-alpine` container, which is pulled on the first run, and never touch your development database. Each test gets a fresh database copied from a template.

CI builds and tests in Release and treats warnings as errors. To check a change the way CI does:

```
dotnet build ChurchConnections.slnx --configuration Release -warnaserror
dotnet test ChurchConnections.slnx --configuration Release --no-build
```

## Changing the schema

Change the entities and their configuration, then add a migration:

```
dotnet ef migrations add <Name> --project src/ChurchConnections.Domain --output-dir Migrations
```

`dotnet ef` reaches the database through the `CHURCHCONNECTIONS_DB` environment variable, and falls back to the local development database. A test fails while the model has changes that no migration covers. See "Adding a migration" in [architecture.md](architecture.md) for the details, including the constraints the `Initial` migration adds by hand.

## Development-only things

- **`/sample`** shows every shared drawing component on one page. It is not linked from anywhere.
- **The sign-in code in the log** comes from the development email implementation. It refuses to start in Production, so a deployed copy needs a real `ISendEmailProcessor` registered in `Program.cs` before anyone can sign in. No provider has been chosen yet.
- **`load-invented-church`** refuses to run outside Development.
- **The sign-in cookie** is marked Secure only outside Development, which is why plain `http://localhost` works here.

## When something goes wrong

| What you see | Why, and what to do |
| --- | --- |
| `Failed to connect to 127.0.0.1:5432` | The database is not running. Start Docker Desktop, then `docker start churchconnections-db`. |
| `relation "..." does not exist` | The database is not migrated. Run `migrate`. |
| `Church 1 already has a Login, so nothing was created.` | This database already has Logins, perhaps from the invented church. Use a separate database for option B. |
| The code page appears but no code is in the log | That email has no Login in this database. Check the address and the connection string. |
| Sign-in is locked | Five wrong codes. Wait 15 minutes, or start over. |
| Tests fail with a Docker error | Docker Desktop is not running. |
