# Deploying a release

How Church Connections gets to production: the Azure resources, then the same steps for every release. The hosting decision is [ADR 0007](adr/0007-blazor-postgresql-azure.md). To run it on your own machine, see [local-development.md](local-development.md).

The commands are for PowerShell on Windows and assume the [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli), signed in with `az login`.

## Before the first release

Two things are not built yet.

1. **An email provider.** Only the development email exists, and it refuses to run in Production. In a deployed copy the sign-in page fails, so nobody can sign in. Choose a provider, write an implementation of `ISendEmailProcessor`, and register it in `Program.cs` in place of `AddDevelopmentEmail()`. The provider is still listed under "Not yet decided" in [architecture.md](architecture.md).
2. **The release workflow.** ADR 0007 plans for GitHub Actions to deploy when a release is published. Only `ci.yml` exists today, which builds and tests. Until a deploy workflow is added, release by hand as below. The steps are written so a workflow can do the same later.

## What production is

- **One Azure App Service** web app: Linux, .NET 10, one instance.
- **One Azure Database for PostgreSQL**, Flexible Server, PostgreSQL 17, with automatic backups.
- **One environment.** No staging until there is a second maintainer or a second church ([architecture.md](architecture.md), "Delivery").
- **A release is a GitHub release made from `main`.** Migrations are a separate step from deploying, and the application never applies them when it starts.

## One-time setup

The names below are examples. Pick your own and use them throughout.

| Thing | Example |
| --- | --- |
| Resource group | `rg-churchconnections` |
| PostgreSQL server | `churchconnections-db` |
| Database | `churchconnections` |
| Web app | `churchconnections` (so `https://churchconnections.azurewebsites.net`) |

### 1. The database

Create an **Azure Database for PostgreSQL, Flexible Server**:

- **Version 17**, the version the tests run against.
- **Burstable B1ms** is plenty for one congregation.
- **Same region** as the web app.
- **Backup retention:** the default is 7 days. Consider raising it to 35. The data is pastoral and hard to recreate.
- **Networking:** public access, with **"Allow public access from any Azure service within Azure to this server"** turned on so the web app can reach it. Add no other firewall rules yet. You add your own address only while running a command (see "Reaching the database from your machine" below).
- **An admin user and a strong password.** Keep them in a password manager, never in the repository.

Then create the database:

```
az postgres flexible-server db create --resource-group rg-churchconnections --server-name churchconnections-db --database-name churchconnections
```

The connection string has this form:

```
Host=churchconnections-db.postgres.database.azure.com;Port=5432;Database=churchconnections;Username=<admin>;Password=<password>;Ssl Mode=Require
```

### 2. The web app

Create an **App Service web app**:

- **Publish:** Code.
- **Runtime stack:** .NET 10.
- **Operating system:** Linux.
- **Region:** the database's.
- **Plan:** Basic B1 or higher. The Free and Shared plans have no "Always On", which the application needs (see below).

Then, under **Settings › Configuration › General settings**:

| Setting | Value | Why |
| --- | --- | --- |
| HTTPS Only | On | The sign-in cookie is sent only over HTTPS outside development. App Service redirects plain HTTP. |
| Minimum TLS version | 1.2 | |
| Web sockets | On | The interactive parts of the pages run over a live connection. |
| Always On | On | A background job saves each month's Coverage counts. It runs only while the application is awake, and a month it misses stays a gap in Insights. |
| Session affinity (ARR affinity) | On | Keeps a browser on the same instance if you ever scale out. With one instance it changes nothing. |
| FTP and SCM basic authentication | Off | Deploy with the Azure CLI, which signs in with your Azure account. |

Under **Settings › Environment variables › App settings**, add:

| Name | Value |
| --- | --- |
| `ConnectionStrings__ChurchConnections` | The connection string above. A Key Vault reference works here too. |
| `Access__SignInAddress` | The address people sign in at, such as `https://churchconnections.azurewebsites.net`. The invitation email says it. |

Don't set `ASPNETCORE_ENVIRONMENT`: unset means Production, which is right. Every `Access:*` setting in [local-development.md](local-development.md) can be set here the same way, as `Access__Name`. Add the email provider's settings here once it exists.

**About sign-in keys:** App Service keeps ASP.NET Core's data protection keys on its shared storage. Sign-in cookies therefore survive restarts and deployments, and nothing needs configuring. Don't add deployment slots without moving those keys somewhere both slots share. Each slot has its own keys, so a swap would sign everyone out.

A custom domain with a free App Service managed certificate can be added at any time. Update `Access__SignInAddress` when you do.

### 3. The first deployment and the first Admin

Do a release (next section) as usual. Then, still on the release's build, create the first Admin with the same database access as the `migrate` step:

```
$env:ConnectionStrings__ChurchConnections = Read-Host "Production connection string"
dotnet publish\ChurchConnections.Web.dll create-first-admin --Access:FirstAdminEmail=<their address> "--Access:FirstChurchName=<the church's name>"
```

It creates the church with its default configuration and an Admin Login for that address. It prints `Created the first Admin Login for church 1.` Running it again changes nothing once the church has a Login.

That person signs in at the site with a code sent to their email. From then on, they invite everyone else from **Settings › Logins and Roles**.

This is the one place a real address is typed. Type it at the command line only, never into a file in the repository, an issue, or `appsettings.json`.

## Releasing

### 1. Check what is going out

- CI is green on `main`.
- Look at the migrations since the last release:

  ```
  git diff <last-release-tag>..main --stat -- src/ChurchConnections.Domain/Migrations
  ```

  Read each new migration. Adding tables, columns and rows is safe while the old version is still running. Dropping or renaming something the running version uses is not. For that kind of release, stop the app before migrating (step 4).

### 2. Publish the GitHub release

```
gh release create v1.0.0 --target main --generate-notes
```

Use the next version number. The tag is what you roll back to.

### 3. Build that release

From a clean checkout of the tag:

```
git fetch --tags
git checkout v1.0.0
dotnet publish src/ChurchConnections.Web --configuration Release --output publish
Compress-Archive -Path publish\* -DestinationPath app.zip -Force
```

### 4. Migrate the database

Note the time first, in UTC. If the release has to be undone, the database can be restored to just before this moment.

See "Reaching the database from your machine" below to let your address through. Then:

```
$env:ConnectionStrings__ChurchConnections = Read-Host "Production connection string"
dotnet publish\ChurchConnections.Web.dll migrate
```

It prints `The database is up to date.` It applies only migrations not yet applied, so it is safe to run when there are none.

`Read-Host` keeps the password out of your PowerShell history. Close the terminal when you're done, or clear the variable with `Remove-Item Env:ConnectionStrings__ChurchConnections`.

Migrating before deploying means the new code never runs against the old schema. If step 1 found a migration that drops or renames something, stop the app before migrating:

```
az webapp stop --resource-group rg-churchconnections --name churchconnections
```

Start it again after deploying.

### 5. Deploy

```
az webapp deploy --resource-group rg-churchconnections --name churchconnections --src-path app.zip --type zip
```

App Service replaces the files and restarts the application. A page left open during the restart loses its live connection and asks to be reloaded. Signed-in people stay signed in. Release when nobody is in the middle of logging a Connection.

### 6. Check it

- Open the site and sign in.
- Open a page the release changed.
- Watch the log for a minute:

  ```
  az webapp log tail --resource-group rg-churchconnections --name churchconnections
  ```

  For the log to show the application's own messages, turn on **App Service logs › Application logging (Filesystem)** once.

Remove the firewall rule you added in step 4.

## Undoing a release

- **The code:** check out the previous release's tag, then repeat "Build that release" and "Deploy". This is safe when the release's migrations only added things, because the old code ignores what it doesn't know.
- **The database:** migrations are never undone automatically. If the new schema breaks the old code, or the data went wrong, restore the database. Use **point-in-time restore** to the time you noted in step 4. Azure restores to a new server. Point `ConnectionStrings__ChurchConnections` at the new server, and deploy the previous release. Anything entered after that time is lost, so tell the users.

Try a point-in-time restore once before you need it.

## Reaching the database from your machine

`migrate` and `create-first-admin` run on your machine, against the production database. While you run them, allow your address:

```
az postgres flexible-server firewall-rule create --resource-group rg-churchconnections --name churchconnections-db --rule-name release --start-ip-address <your public IP> --end-ip-address <your public IP>
```

Remove it as soon as you're done:

```
az postgres flexible-server firewall-rule delete --resource-group rg-churchconnections --name churchconnections-db --rule-name release --yes
```

These commands need the .NET 10 SDK or runtime on your machine. `ASPNETCORE_ENVIRONMENT` must be unset, so they run as Production. `load-invented-church` refuses to run in Production, so invented data can never be loaded into the real database by mistake.

## Running it day to day

- **Backups** are automatic. Check the retention once a year.
- **Logs** never contain sign-in codes in production. The development email that writes them refuses to run there.
- **"Today"** is the date in UTC, wherever the server is, so App Service's time zone setting changes nothing.
- **.NET patches** are applied by App Service within the .NET 10 runtime stack. Moving to a new major version is a code change and a release.
- **Scaling out** to more than one instance works with ARR affinity on, but one congregation does not need it.

## When something goes wrong

| What you see | Why, and what to do |
| --- | --- |
| The site sends everyone to sign-in, and the sign-in page fails. The log shows `The development email implementation ... must not be used in production.` | No email provider is registered. See "Before the first release". |
| The app does not start, with `The connection string 'ChurchConnections' is not set.` | The `ConnectionStrings__ChurchConnections` app setting is missing or misspelled. It needs two underscores. |
| Timeouts connecting to the database | From the app: "Allow public access from any Azure service" is off. From your machine: your firewall rule is missing, or your address changed. |
| Pages load, but buttons do nothing, or a "reconnecting" message keeps showing | Web sockets are off. |
| Everyone was signed out after a deployment | The data protection keys changed. Look for a slot swap or a change to how the app is hosted. |
| A month is missing from the Coverage counts in Insights | The app was asleep for that whole month. Turn on Always On. |
| The invitation email gives no address to sign in at | `Access__SignInAddress` is not set. |
| `relation "..." does not exist` in the log | The release was deployed without running `migrate`. Run it. |

Known issue: in production, the error page itself requires sign-in. A visitor who is signed out and hits an error is sent to the sign-in page instead of seeing "Something went wrong".
