# GameRecordDB

**Side A / Side B** is a personal collection manager for vinyl records and video games. Keep album details, cover art links, and artist notes alongside a game library organized by console.

The project is built with ASP.NET Core MVC on .NET 10, Entity Framework Core, and Microsoft SQL Server. Its responsive interface provides separate Games and Records views, with add, edit, and remove workflows.

## Features

- **Games:** browse the whole collection or filter by console; record each game's year, genre, and publisher.
- **Records:** catalog artist, album, genre, and year; save album notes and an optional cover-image URL; view a dedicated album info screen.
- **Console catalogue:** starts with NES, SNES, Mega Drive, Master System, Game Boy, Nintendo 64, PlayStation, and Other.
- **Database migrations:** EF Core migrations create and evolve the SQL Server schema.
- **IIS publishing:** a PowerShell script builds and publishes a release, applies migrations, configures IIS, and smoke-tests the local site.

## Technology

- .NET 10 / ASP.NET Core MVC
- Entity Framework Core 10
- Microsoft SQL Server (LocalDB for local development; SQL Server Express is used by the documented local IIS setup)
- xUnit integration tests with `WebApplicationFactory` and isolated in-memory SQLite
- Bootstrap and custom responsive CSS

## Quick start

### Requirements

- .NET 10 SDK
- SQL Server LocalDB or another SQL Server instance

From the repository root, initialize the local database and start the application:

```powershell
cd .\CollectionManager
dotnet tool restore
dotnet restore
dotnet ef database update
dotnet run
```

The development connection string in `appsettings.json` targets `(localdb)\MSSQLLocalDB`. To use another SQL Server, set `ConnectionStrings__DefaultConnection` in your environment before running the migration and app. Do not put credentials in committed configuration files.

## Tests

Run the integration suite from the repository root:

```powershell
dotnet test .\RecordGameDB.sln
```

The tests exercise the MVC request pipeline using an isolated SQLite database; they do not touch the development or IIS SQL Server databases.

## IIS deployment

The one-command deployment wrapper is:

```powershell
cd .\CollectionManager
.\deploy\Deploy.ps1
```

Run it from an elevated PowerShell session on a machine with IIS, the .NET 10 Hosting Bundle, and SQL Server Express installed. Run tests separately before deployment; the wrapper deliberately does not rerun them. It publishes to a timestamped release folder, applies pending migrations, switches the IIS site, and runs an HTTP smoke test.

**Security note:** the documented IIS binding is localhost-only (`http://127.0.0.1:8085`). The application has no authentication and is not configured for public access. Do not expose it to other machines or the internet without adding authentication, HTTPS, and appropriate operational controls.

## Documentation

- [User guide](CollectionManager/docs/user-guide.md)
- [Developer guide](CollectionManager/docs/developer-guide.md) — architecture, local development, tests, migrations, legacy database baseline, and deployment.
