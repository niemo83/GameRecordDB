# Developer guide

## Architecture

The application uses ASP.NET Core MVC on .NET 10, EF Core 10, and SQL Server.

```text
Browser
  -> MVC routes and controllers (GamesController, RecordsController)
  -> form view models and server-side validation
  -> CollectionDbContext (EF Core)
  -> SQL Server (Games, Records, Consoles)
```

- `Controllers/` handles requests, validation, and CRUD operations.
- `Models/` contains persistence entities and request/view models.
- `Data/CollectionDbContext.cs` defines EF Core relationships and the seeded console catalogue.
- `Views/` contains Razor screens and forms.
- `Migrations/` versions schema changes. The app does not perform schema changes during web startup.
- `deploy/Configure-IIS.ps1` provisions a localhost-only IIS site and performs migrations as the elevated deployment identity, before granting the app pool its runtime data permissions.

`Game.ConsoleSystemId` is a required foreign key to `ConsoleSystem`; deleting a console that still has games is restricted. Records are independent.

## Requirements and local development

- .NET 10 SDK
- SQL Server LocalDB or another SQL Server instance

From the `CollectionManager` directory:

```powershell
dotnet tool restore
dotnet restore
dotnet ef database update
dotnet run
```

The default development connection string targets `(localdb)\MSSQLLocalDB`. Override it without editing the checked-in settings:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=CollectionManager;Trusted_Connection=True;TrustServerCertificate=True"
dotnet ef database update
dotnet run
```

The application requires a configured `ConnectionStrings:DefaultConnection` and an initialized database. EF migrations insert the default console rows on a new database.

## Tests

The xUnit integration-test project is `..\CollectionManager.Tests`. It uses `WebApplicationFactory` and a private in-memory SQLite connection per test; it does not connect to, create, or delete the development or IIS SQL Server databases.

```powershell
dotnet test ..\CollectionManager.Tests\CollectionManager.Tests.csproj
```

Tests exercise the MVC request pipeline, anti-forgery validation, game/record CRUD, console filtering, server-side validation, album notes, and safe rendering of user-controlled confirmation text. SQLite is chosen for isolated repeatable request tests; it does not replace a SQL Server deployment smoke test.

## Schema changes and migrations

Create and review migrations with the local EF tool:

```powershell
dotnet ef migrations add DescribeTheSchemaChange
dotnet ef migrations has-pending-model-changes
dotnet ef database update
```

Do not edit an applied migration. Add a new migration for later changes and test it on a disposable database before deployment. The IIS setup script applies migrations using the elevated deployment account; the app-pool identity receives data-reader and data-writer roles, not schema-owner rights.

### Existing IIS database created with `EnsureCreated`

The existing IIS database predates migrations and contains collection data. The deployment script intentionally stops if it finds the old tables without `__EFMigrationsHistory`; applying the initial migration directly would attempt to create tables that already exist. **Do not drop or recreate this database.**

Before any code release that uses migrations:

1. Back up the SQL Server database and verify the backup can be restored.
2. Compare the existing `Consoles`, `Games`, and `Records` tables, keys, columns, and indexes with `Migrations/20261213155811_InitialCreate.cs`.
3. If—and only if—the schema is equivalent, baseline the database by recording migration `20261213155811_InitialCreate` in `dbo.__EFMigrationsHistory` with product version `10.0.15`. This marks the existing schema as represented by that migration; it does not create, alter, or seed application tables.
4. If the schema differs, prepare and review a data-preserving migration from its actual schema instead. Do not insert the baseline row to bypass a mismatch.
5. After the baseline has been separately approved and applied, rerun the deployment script.

After backup and schema verification, run the [initial migration baseline script](../deploy/Baseline-InitialMigration.sql) against `CollectionManager` using a SQL Server administrative connection.

This only checks that the expected tables exist, not that every column, constraint, and index matches. Run it only after the manual schema comparison above; table existence alone is not sufficient.

No schema operation against the currently deployed IIS database is performed by this code change.

## IIS deployment

Prerequisites: IIS, the .NET 10 Hosting Bundle, SQL Server Express using instance `SQLEXPRESS`, and an elevated PowerShell session. From the project directory:

```powershell
.\deploy\Deploy.ps1
```

Run the wrapper from the project directory in elevated PowerShell. It prompts before changing the deployment, restores the local EF tool, publishes a Release build into a unique timestamped folder outside the project tree, then calls `Configure-IIS.ps1`. It does **not** run tests; run them separately before deploying:

```powershell
dotnet test ..\CollectionManager.Tests\CollectionManager.Tests.csproj
```

The setup step binds `RecordGameCollection` to `127.0.0.1:8085`, creates/updates the database with EF migrations, configures the app-pool identity, switches the site's physical path, and smoke-tests the Games page. For an existing `EnsureCreated` database, follow the baseline section before running the wrapper; it deliberately refuses to infer that migration history is safe.

The wrapper keeps prior timestamped releases for rollback and does not delete old folders. `-WhatIf` previews the planned release path without publishing or changing IIS. An alternate release root can be supplied with `-ReleaseRoot`, but it must be outside the project directory.

The script writes the SQL Express connection string into the published `web.config`, grants the pool read/execute access to the publish directory, and grants the runtime SQL principal `db_datareader` and `db_datawriter`. A publish overwrites `web.config`; rerun the deployment setup after publishing. Do not expose the site publicly: authentication and HTTPS termination are not configured in this POC.

## Operational notes

- Back up the database before deploying schema changes.
- Keep secrets out of source control; use protected environment configuration for non-integrated SQL credentials.
- Cover images are external browser requests. Use trusted HTTPS image URLs and consider a managed upload/storage feature if external requests are undesirable.
- Add authentication/authorization, HTTPS, a production logging strategy, and a reviewed backup/restore procedure before multi-user or public deployment.
