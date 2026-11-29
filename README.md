# WalkIn Day Planner

Lists **walk-in interview drives open on a chosen day**, filtered by your searches
(default: `.NET Developer`, `Azure .NET Developer`). The full plan is in
[PROJECT_IDEAS.md](PROJECT_IDEAS.md); what was learned in each phase is in [docs/](docs/).

**Status:** Phase 0 (foundations) and Phase 1 (domain + local API) are done.

## Run it

Requirements: .NET SDK 10 (see [global.json](global.json)) and SQL Server LocalDB
(comes with Visual Studio; check with `sqllocaldb info`).

```powershell
dotnet run --project src/WalkIn.Api --launch-profile http
```

In Development, the API creates the `WalkInDayPlanner` LocalDB database, applies
migrations and seeds demo drives dated around today. Then:

```
GET http://localhost:5080/api/walkins                                   # today, default searches
GET http://localhost:5080/api/walkins?date=2026-12-05&q=Blazor&q=Azure  # a day, your searches
GET http://localhost:5080/openapi/v1.json                               # OpenAPI document
```

Or open [src/WalkIn.Api/WalkIn.Api.http](src/WalkIn.Api/WalkIn.Api.http) in VS Code (REST Client) or Visual Studio.

- `date`: `yyyy-MM-dd`. Leave it out to mean *today in India* (IST), not server time.
- `q`: a search phrase; repeat it for more. Every word in a phrase must appear in the
  drive's title, role, company or skills; any phrase may match.

### Use your own SQL Server instead of LocalDB

Store the connection string in **user-secrets**. They are kept in your Windows profile,
never in git, and override `appsettings.Development.json` in Development:

```powershell
dotnet user-secrets set "ConnectionStrings:WalkIn" "Server=localhost;Database=WalkInDayPlanner;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true" --project src/WalkIn.Api
```

Use `Server=localhost\SQLEXPRESS` for an Express named instance. `TrustServerCertificate=True`
is needed because local SQL Server uses a self-signed certificate. Local use only; Azure SQL
gets a proper certificate and Managed Identity in Phase 4. To go back to LocalDB:
`dotnet user-secrets remove "ConnectionStrings:WalkIn" --project src/WalkIn.Api`.

Demo data is dated relative to the day it was first seeded. To re-seed around today:

```powershell
dotnet ef database drop --project src/WalkIn.Infrastructure --startup-project src/WalkIn.Api
```

## Test it

```powershell
dotnet test
```

| Project | What it checks |
|---|---|
| `WalkIn.Domain.Tests` | Value objects, `WalkInDrive` rules, specifications |
| `WalkIn.Application.Tests` | `GetWalkInsForDay` handler (fake repository + fake clock), mediator pipeline |
| `WalkIn.Api.IntegrationTests` | The real HTTP API + EF Core against in-memory SQLite |
| `WalkIn.ArchitectureTests` | Clean Architecture dependency rules |

## Database changes

Migrations are SQL Server migrations in `src/WalkIn.Infrastructure/Persistence/Migrations`.
After changing the model:

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project src/WalkIn.Infrastructure --startup-project src/WalkIn.Api --output-dir Persistence/Migrations
```

## Layout

```
src/
  WalkIn.Domain/          entities, value objects, specifications, domain events (no dependencies)
  WalkIn.Application/     queries/commands + handlers, mediator, ports (interfaces), options
  WalkIn.Infrastructure/  EF Core DbContext, mappings, repository, migrations, demo seed
  WalkIn.Api/             Minimal API endpoints; composition root
tests/                    one test project per layer + architecture tests
.github/workflows/ci.yml  build + test on every push and pull request
```

The other projects in PROJECT_IDEAS.md §11 (Extraction, Web, UI.Shared, Functions,
Mobile, AppHost, ServiceDefaults) are added in the phase that needs them.
