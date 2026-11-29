# Phase 0: Foundations

## What was built

- A .NET 10 solution (`WalkInDayPlanner.slnx`, the new XML solution format) with four
  source projects and four test projects.
- Repo-wide build settings, a pinned SDK, central package versions.
- Architecture tests that enforce the layer rules.
- A GitHub Actions CI workflow that builds and tests on every push and pull request.

## Clean Architecture

```
Api  ──►  Application  ──►  Domain
 │             ▲
 └──►  Infrastructure (implements Application's interfaces)
```

- **Domain** holds the business: `WalkInDrive`, its value objects and rules. It references
  nothing, not even NuGet packages, so business rules can't accidentally depend on EF Core
  or ASP.NET, and they are trivial to unit test.
- **Application** holds use cases (`GetWalkInsForDayQuery`) and the *ports* it needs, e.g.
  `IWalkInDriveRepository`. It says *what* it needs, not *how*.
- **Infrastructure** provides the *how*: EF Core, and later Azure SDKs and source adapters.
- **Api** is the *composition root*: the one place that knows every layer and wires them
  together with dependency injection.

Why: you can swap SQL Server for Azure SQL, add Azure AI Search, or put a Blazor UI on
top without touching the business rules. Each layer is tested on its own.

**Dependency inversion** is what makes this work: Application defines
`IWalkInDriveRepository`, Infrastructure implements it. The arrow at compile time
points *inward* (Infrastructure → Application), even though at runtime Application
calls into Infrastructure.

## Architecture tests

`tests/WalkIn.ArchitectureTests` uses NetArchTest to fail the build if, for example, a
domain type uses `Microsoft.EntityFrameworkCore` or an Application type uses
`WalkIn.Infrastructure`. A rule that isn't checked tends to get broken in a hurry
before a deadline; a red CI build stops that.

Also checked: request handlers are `internal sealed`, so the only way to run a use case
is through the mediator (and therefore through its logging/validation pipeline).

## Build settings

| File | Why |
|---|---|
| `global.json` | Pins the SDK so every machine and CI builds with the same compiler. |
| `Directory.Build.props` | Settings for every project: `net10.0`, nullable reference types, warnings as errors. |
| `Directory.Packages.props` | **Central Package Management**: all NuGet versions in one file. |
| `nuget.config` | Only nuget.org, so a machine-wide feed can't change what gets restored. |
| `.config/dotnet-tools.json` | Local tool manifest: `dotnet tool restore` installs the same `dotnet-ef` for everyone. |
| `.editorconfig` | Code style, enforced during build (`EnforceCodeStyleInBuild`). |

## CI (`.github/workflows/ci.yml`)

Restore → build (Release) → test, on Ubuntu. The test results (`.trx`) are uploaded as
an artifact. The integration tests use in-memory SQLite, so the runner needs no database.

## Deliberately not done yet

- **.NET Aspire (AppHost + ServiceDefaults)**: most useful once there are several
  services and containers (SQL, Redis, emulators). Docker isn't installed yet; add it
  with Phase 3 (Blazor web + API) or when installing Docker Desktop.
- **Projects for later phases** (Extraction, Web, Functions, Mobile, …) are created when
  their phase starts. Empty projects only add build time, and Mobile needs the MAUI workload.
