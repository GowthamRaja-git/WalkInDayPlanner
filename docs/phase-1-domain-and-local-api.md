# Phase 1: Domain model and local API

## What was built

- `WalkInDrive` aggregate with value objects: `DateRange`, `TimeWindow`,
  `ExperienceRange`, `Skill`, `Venue`, `GeoPoint`, `Company`, `Contact`, `DriveSource`.
- Specifications: `OpenOnDateSpecification`, `MatchesKeywordsSpecification`.
- `GetWalkInsForDayQuery` + handler, dispatched by a small hand-written mediator.
- EF Core 10 with SQL Server LocalDB (dev) and SQLite (tests), migrations, demo seed.
- `GET /api/walkins?date=&q=` Minimal API endpoint.
- 84 tests: domain, application, integration, architecture.

Request flow:

```
GET /api/walkins?date=2026-12-05&q=Blazor
  → WalkInEndpoints.GetForDay           (HTTP → query object)
  → ISender.Send(GetWalkInsForDayQuery) (mediator)
  → LoggingBehavior                     (pipeline / decorator)
  → GetWalkInsForDayHandler             (use case: builds the specification)
  → IWalkInDriveRepository.ListAsync    (port)
  → WalkInDriveRepository (EF Core)     (spec expression → SQL WHERE)
```

## Patterns introduced

### Value Object — `src/WalkIn.Domain/WalkIns/ValueObjects`
Small immutable types defined by their values. `DateRange(5 Dec, 3 Dec)` throws, so an
invalid range can never exist and nothing downstream has to re-check it. C# `record`s
give value equality for free; `Skill` overrides it to ignore case (`c#` == `C#`).

### Entity and Aggregate Root — `WalkInDrive`
Has an identity (`WalkInDriveId`, a *strongly-typed id* so it can't be mixed up with other
Guids). All changes go through methods (`Publish`, `Expire`, `Flag`) that enforce the
status rules (only a draft or flagged drive can be published, an expired drive
can't be flagged, …). Setters are private. A **factory method** (`CreateDraft`) is the
only way to create one, so every new drive starts valid and in `Draft`.

### Domain Events — `WalkInPublished`, `WalkInExpired`, `WalkInFlagged`
The entity *records* what happened; it doesn't send notifications itself. Nothing
dispatches them yet. In Phase 6 the Outbox pattern will save them in the same
transaction and publish them to Service Bus.

### Specification — `src/WalkIn.Domain/WalkIns/Specifications`
A business rule as an object holding an **expression tree**. The same rule:
- runs **in memory** via `IsSatisfiedBy` (`WalkInDrive.IsOpenOn` uses it, as do the fake repository in tests),
- becomes **SQL** when passed to EF Core's `Where`.

So "open on a day" is written once. Specs compose with `And` / `Or` / `Not`:
`MatchesKeywordsSpecification` is built from one small `SearchTextContainsSpecification`
per word: AND inside a phrase, OR across phrases. Combining two lambdas requires
rewriting the second one's parameter (`ExpressionCombiner`), or EF can't translate it.

*Placement note:* PROJECT_IDEAS.md lists specifications under Application. They live in
Domain here because they *are* domain rules and the entity uses them. They only need
`System.Linq.Expressions`, which is part of the base library, so Domain stays framework-free.

### CQRS + Mediator — `src/WalkIn.Application/Abstractions/Messaging`
- **CQRS**: `IQuery<T>` (reads) and `ICommand<T>` (writes) are separate request types
  with separate handlers. Reads can later go to a cache or Azure AI Search without
  touching writes.
- **Mediator**: the endpoint calls `ISender.Send(query)` and doesn't know the handler.
  `Sender` is about 60 lines: it finds the handler in DI, builds the pipeline, runs it.
  We don't use MediatR, which needs a commercial license since v13.
- **Pipeline behaviors (Decorator)**: `LoggingBehavior` wraps every handler. Validation
  and caching will be added the same way, without editing any handler.

### Repository — `IWalkInDriveRepository`
A port in Application, implemented with EF Core in Infrastructure. It takes a
specification, so it stays generic: no `GetOpenOnDateMatchingKeywords` method.
EF Core's `DbContext` is itself a Unit of Work (it tracks changes; `SaveChanges` is one
transaction), which matters once commands arrive.

### Options pattern — `SearchDefaultsOptions`, `DatabaseOptions`
Typed settings bound from `appsettings.json`. The default searches and the time zone
are configuration, not code.

### Injected clock — `TimeProvider`
The handler never calls `DateTime.Now`. "Today" is computed from `TimeProvider` in the
configured time zone (`Asia/Kolkata`). That matters: at 20:00 UTC on 4 Dec it is already
5 Dec in India, and Azure servers run on UTC. Tests use `FakeTimeProvider` to pin the time.

### Test Data Builder — `tests/WalkIn.Domain.Tests/Builders/WalkInDriveBuilder.cs`
Each test starts from a valid drive and changes only what it's about. It is shared with
the other test projects by linking the file.

## EF Core notes

- **Complex types** map value objects to columns of the owning table (`FromDate`,
  `ToDate`, `VenueCity`, …). They have no key and no table of their own, which fits value
  objects. `Venue.Location` is an *optional* nested complex type (null until geocoded).
- **JSON columns**: `Skills` (a complex collection) and `DocumentsToBring` (a primitive collection).
- Things the domain had to accommodate (worth knowing for interviews):
  - A complex collection must be an `IList<T>`; the domain exposes `IReadOnlyList<Skill>`,
    so EF maps the private `_skills` field instead.
  - A nested complex type can't be a constructor parameter, so `Venue` has a private
    constructor for EF.
  - Get-only properties inside a JSON complex type must be mapped explicitly.
- **Two providers.** SQL Server (LocalDB now, Azure SQL in Phase 4) uses migrations;
  SQLite (tests) uses `EnsureCreated`. Keyword search runs against a lower-cased
  `SearchText` column so "contains" behaves the same on both. SQLite's `instr` is
  case-sensitive, SQL Server's default collation isn't.
- DbContext settings are read **lazily** inside `AddDbContext((sp, options) => …)`, so
  integration tests can override configuration after `Program.cs` has run.
- Migrations on startup are for local development only. In Azure they run from the
  pipeline (Phase 4).

## Testing notes

- **Integration tests** use `WebApplicationFactory<Program>`: the real app in memory,
  with a shared in-memory SQLite database kept alive by one open connection. They run
  on any machine and in CI. Once Docker is installed, Testcontainers can run the same tests
  against real SQL Server, which would catch provider differences.
- The application tests use a **hand-written fake repository** instead of a mocking
  library: it applies the same specification in memory, so tests check behaviour, not calls.

## Next (Phase 2)

Paste text → rule-based extractor chain (Chain of Responsibility, Template Method) →
review → `SaveDriveCommand` (the first command, which brings in Unit of Work, validation
behavior and the Result pattern). Also worth adding then: `GET /api/walkins/{id}`, a city
filter, and a FluentValidation pipeline behavior (e.g. limit the number of `q` values).
