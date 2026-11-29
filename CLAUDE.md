# WalkIn Day Planner

Web app + iOS app that lists **walk-in interview drives open on a chosen day**, filtered by the user's searches (defaults: ".NET Developer", "Azure .NET Developer"), and plans which ones to attend.

**The owner's main goal is to learn .NET and Azure thoroughly** through this project. So:
- Use proper design patterns and Clean Architecture as laid out in `PROJECT_IDEAS.md` (the full plan: features, patterns table, Azure services, domain model, API sketch, solution structure, roadmap).
- Explain *why* a pattern or Azure service is used when introducing it (a short note in the code or in `docs/`), so the work teaches as it goes.
- Build in the roadmap phases from `PROJECT_IDEAS.md` §13, one phase at a time, with tests. Don't jump ahead to Azure resources before the local app works.

## Environment (checked 2026-11-29)
- Windows 11, .NET SDKs 10.0.102 and 9.0.302 → target **net10.0**.
- Git installed. **Docker is not installed**, so Testcontainers and Aspire-managed SQL containers won't run yet. For local DB use SQL Server LocalDB if available, else SQLite, behind EF Core so it can switch to Azure SQL later. Mention Docker Desktop as an optional install when it becomes useful.
- No Mac: iOS (MAUI) work comes late (Phase 9); the web app/PWA comes first.

## Conventions
- Solution layout per `PROJECT_IDEAS.md` §11 (`src/WalkIn.*`, `tests/WalkIn.*`).
- Dependencies point inward: Domain has no framework references (enforce with an architecture test).
- Don't use MediatR (commercial license since v13); write a small mediator or use a free source-generated one.
- Data sources must respect site terms: no scraping job portals that forbid it.
- Keep secrets out of the repo (user-secrets locally, Key Vault in Azure).
