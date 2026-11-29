# WalkIn Day Planner: Project Ideas and Plan

**One line:** a web app and an iPhone app that show **walk-in interview drives for a chosen day**, filtered by your search (default: **.NET Developer** and **Azure .NET Developer**), and help you plan which ones to attend.

**Real goal:** learn **.NET** and **Azure** end to end by building one real product properly: clean architecture, design patterns, cloud services, CI/CD and a mobile app.

**Effort:** S = a weekend · M = 1–2 weeks · L = 3+ weeks (part-time)

---

## Contents

1. [The problem](#1-the-problem)
2. [What the app does](#2-what-the-app-does)
3. [Where the walk-in data comes from](#3-where-the-walk-in-data-comes-from)
4. [Feature ideas](#4-feature-ideas)
5. [Tech stack](#5-tech-stack)
6. [Architecture](#6-architecture)
7. [Design patterns: where each one fits](#7-design-patterns-where-each-one-fits)
8. [Azure services: what each one teaches](#8-azure-services-what-each-one-teaches)
9. [Domain model](#9-domain-model)
10. [API sketch](#10-api-sketch)
11. [Solution structure](#11-solution-structure)
12. [Testing plan](#12-testing-plan)
13. [Roadmap: build and learn in phases](#13-roadmap-build-and-learn-in-phases)
14. [Costs and accounts](#14-costs-and-accounts)
15. [Risks and honest limits](#15-risks-and-honest-limits)
16. [Resume description (STAR)](#16-resume-description-star)

---

## 1. The problem

Walk-in drives are a fast way to get interviews in India, but finding them is painful:

- They are **scattered**: job portals, job-alert emails, LinkedIn posts, Telegram and WhatsApp groups, company career pages.
- The **date, time and venue are buried in free text**: "Walk-in on 3rd–5th Dec, 10 AM–1 PM, Ground floor, Tidel Park".
- You can't easily answer **"which .NET walk-ins can I attend on Saturday, and in what order?"**
- Drives expire quickly, some are **fake** (they ask for a "registration fee"), and you forget which ones you already attended.

**WalkIn Day Planner** turns that into: **pick a day → see matching walk-ins → plan the route → get reminded → track the result.**

It's the same recipe as MailExtracter: **collect messy text → extract structured data → let the user act on it.**

---

## 2. What the app does

### Main screen: "Walk-ins for Today"

```
┌──────────────────────────────────────────────────────┐
│  ◀  Sat, 05 Dec 2026  ▶          📅          🔍        │
│  Search: [.NET Developer] [Azure .NET Developer] [+]  │
│  City: Chennai ▾   Exp: 3 yrs ▾   Distance: 15 km ▾   │
├──────────────────────────────────────────────────────┤
│  ● Acme Tech · .NET Developer (3–6 yrs)              │
│    10:00 AM – 1:00 PM · Guindy · 6.2 km · ✅ verified │
│    C#, ASP.NET Core, Azure, SQL       [Plan] [Save]  │
│  ● Contoso · Azure Developer (2–5 yrs)               │
│    11:00 AM – 3:00 PM · OMR · 14 km  · ⚠ unverified  │
│    .NET 8, Azure Functions, AKS       [Plan] [Save]  │
└──────────────────────────────────────────────────────┘
```

- **Defaults:** today's date, searches `.NET Developer` + `Azure .NET Developer`, your city.
- **Any day:** use ◀ ▶ or the calendar to see the walk-ins open on that date. A drive running 3–5 Dec shows on all three days.
- **Your searches:** add or remove keywords (e.g. "Blazor", "C# WPF"). Saved per user.

### Day Plan screen

Pick 2–3 drives → the app orders them by time and distance, shows travel time between venues on a map, and warns about clashes ("You can't reach Contoso by 11:00 if you are at Acme until 12:30").

---

## 3. Where the walk-in data comes from

This is the hardest part, so here is a plan with several sources. Each source is a pluggable **adapter** (see the Strategy and Adapter patterns below), so you can start with one and add more later.

| # | Source | How | Notes |
|---|---|---|---|
| 1 | **Job-alert emails** (Naukri, LinkedIn, Indeed alerts in your Gmail/Outlook) | Gmail API / Microsoft Graph reads alert mails with "walk-in" in them | **Start here.** It's your own data, so it's allowed, and it reuses MailExtracter's ideas. |
| 2 | **Paste a link or text** | User pastes a job post or a WhatsApp/Telegram message | Like MailExtracter's "paste → review". Always works. |
| 3 | **Job-search APIs** | Adzuna API, Jooble API (free keys, India supported); SerpApi Google Jobs (paid) | Legal and structured. Filter results containing "walk-in". |
| 4 | **Telegram channels** | A Telegram bot added to a channel you run, or messages the user forwards to the bot | Many walk-in channels exist; forwarding keeps it legal. |
| 5 | **Company career pages / RSS** | Timer job fetches pages that allow it (check robots.txt and terms) | Few in number, but high quality. |
| 6 | **Community submissions** | Users add a drive; others confirm "I went, it's real" | Builds trust scores later. |

> ⚠️ **Don't scrape Naukri, LinkedIn or Indeed pages directly.** Their terms forbid it and they block bots. Use their **alert emails** (source 1) instead: they send walk-in alerts to you.

### Extraction pipeline (same idea as MailExtracter, now in C#)

```
raw text → clean → detect "walk-in" → extract fields → normalize → deduplicate → score → save
```

Fields to extract: **company, role, skills, experience range, walk-in date range, time window, venue address, city, contact name/phone/email, documents to bring, salary**.

- **Version 1:** regex and rules (dates like "3rd–5th Dec", "10 AM to 1 PM").
- **Version 2:** **Azure OpenAI** returns the same fields as JSON. Keep the rules as a fallback and to check the AI's output.
- **Geocoding:** venue address → latitude/longitude with **Azure Maps**.

---

## 4. Feature ideas

### MVP (must have)
| Feature | What it does |
|---|---|
| **Daily list** | Walk-ins open on the selected date. |
| **Default search** | `.NET Developer`, `Azure .NET Developer`. Editable, saved per user. |
| **Date picker** | Any day; past days are read-only. |
| **Filters** | City, experience, skills, time of day. |
| **Drive details** | Venue with a map link, time, contact, documents to bring, original source link. |
| **Save / Going** | Bookmark a drive or mark "Going". |

### Version 2
| Feature | What it does |
|---|---|
| **Day planner** | Order selected drives by time and travel distance; clash warnings. |
| **Reminders** | Push notification the night before and 1 hour before (iOS + web push). |
| **Add to calendar** | `.ics` file or Outlook/Google calendar. |
| **Skill match score** | "You match 7 of 9 skills" from your profile (like MailExtracter's chips). |
| **Fake drive detector** | Flags fees, free-mail HR addresses, mismatched company domains. |
| **Attended tracker** | After the day: attended / selected / rejected / next round, with notes. |
| **Daily digest** | 7 AM email/push: "4 .NET walk-ins today in Chennai". |

### Later ideas
- **Prep pack per drive:** likely interview questions for the drive's skills.
- **Resume picker:** which resume version to print for this drive.
- **Crowd check:** "12 people marked Going", "queue was long last time".
- **Offline mode** on iPhone for the day's plan (venue, contacts, map).
- **Admin screen:** review low-confidence extractions before they go public.

---

## 5. Tech stack

Chosen to cover the most .NET and Azure skills while sharing as much code as possible.

| Layer | Choice | Why |
|---|---|---|
| Language / runtime | **C# 14 / .NET 10 (LTS)** | Current long-term support release. |
| Backend API | **ASP.NET Core Web API** (Minimal APIs + endpoint groups) | Core .NET backend skill. |
| Web app | **Blazor Web App** (interactive server + WebAssembly) | Full-stack C#; no JavaScript framework needed. |
| iOS app | **.NET MAUI Blazor Hybrid** | Reuses the Blazor UI components inside a native iOS app; native features (notifications, maps, location). |
| Shared UI | **Razor Class Library** | One set of components for both web and iOS. |
| Database | **Azure SQL** + **EF Core 10** | Relational model, migrations, LINQ. |
| Search | **Azure AI Search** (later) | Full-text + filters + geo-distance search. |
| Background jobs | **Azure Functions** (timer + queue triggers, isolated worker) | Ingestion runs separately from the API. |
| Messaging | **Azure Service Bus** | Decouples "fetch" → "extract" → "index". |
| Auth | **Microsoft Entra External ID** | Sign-in with email/Google for public users. |
| Local dev | **.NET Aspire** | Runs API, web, functions, SQL and emulators together with a dashboard. |
| Infra as code | **Bicep** (or `azd` with Bicep) | Repeatable Azure environments. |
| CI/CD | **GitHub Actions** | Build, test, deploy; macOS runner for iOS builds. |
| Observability | **Application Insights** + OpenTelemetry | Logs, traces, metrics. |

> **iOS note:** building and signing an iOS app needs **macOS + Xcode** (a Mac, a cloud Mac, or a GitHub Actions macOS runner) and an **Apple Developer account** for TestFlight/App Store. Develop and test on Windows first using the **web app as an installable PWA on iPhone**, then add MAUI.

---

## 6. Architecture

### Clean Architecture (onion)

```
                ┌──────────────────────────────┐
                │        Presentation          │  Api (Minimal APIs), Web (Blazor),
                │                              │  Mobile (MAUI), Functions
                └──────────────┬───────────────┘
                               │ depends on
                ┌──────────────▼───────────────┐
                │        Application           │  Use cases (CQRS commands/queries),
                │                              │  DTOs, validators, interfaces (ports)
                └──────────────┬───────────────┘
                               │ depends on
                ┌──────────────▼───────────────┐
                │          Domain              │  Entities, value objects, domain events,
                │   (no framework references)  │  business rules
                └──────────────────────────────┘
                               ▲ implements interfaces
                ┌──────────────┴───────────────┐
                │        Infrastructure        │  EF Core, Azure SDKs, Gmail/Adzuna adapters,
                │                              │  Azure OpenAI, Maps, Service Bus, Key Vault
                └──────────────────────────────┘
```

**Rule:** dependencies point inward. Domain knows nothing about EF Core, Azure or HTTP.

### Runtime flow on Azure

```
 Sources (Gmail, Adzuna, Telegram, paste)
        │
        ▼
 Azure Function (timer, every 30 min) ──► Service Bus queue "raw-posts"
                                                  │
                                                  ▼
                                 Azure Function "extract" (rules + Azure OpenAI)
                                                  │
                          ┌───────────────────────┼────────────────────────┐
                          ▼                       ▼                        ▼
                    Azure SQL              Azure AI Search           Azure Maps (geocode)
                          ▲                       ▲
                          │                       │
  Blazor Web / MAUI iOS ──► ASP.NET Core API (App Service or Container Apps)
                                  │
                                  ├── Entra External ID (login)
                                  ├── Key Vault (secrets, via Managed Identity)
                                  └── Notification Hubs ──► APNs (iPhone push)
```

---

## 7. Design patterns: where each one fits

Each pattern solves a real problem in this app. That makes it the best way to learn them.

| Pattern | Where in WalkIn Day Planner | Problem it solves |
|---|---|---|
| **Clean Architecture** | Whole solution | Keeps business rules testable and independent of Azure/EF. |
| **CQRS** | `GetWalkInsForDayQuery`, `SaveDriveCommand` | Reads (heavy, filtered) and writes (rare) evolve separately. |
| **Mediator** | Dispatch commands/queries to handlers | Thin endpoints; cross-cutting behaviors in one place. Write your own small one, or use a source-generated library (note: MediatR is commercially licensed from v13). |
| **Pipeline behaviors (Decorator)** | Validation → logging → caching around every handler | No repeated try/log/validate code. |
| **Repository + Unit of Work** | `IWalkInRepository`, EF Core `DbContext` | Hides persistence from use cases; one transaction per command. |
| **Specification** | `OpenOnDateSpec(date)`, `MatchesKeywordsSpec(...)`, `WithinDistanceSpec(...)` | Reusable, combinable query rules (`spec1.And(spec2)`). |
| **Strategy** | `IWalkInSource` → `GmailAlertSource`, `AdzunaSource`, `TelegramSource`, `PastedTextSource` | Add a new source without touching the others. |
| **Adapter** | Wrap Gmail API / Adzuna JSON into one `RawPost` shape | Different external formats → one internal model. |
| **Factory** | `SourceFactory` builds sources from configuration | Turn sources on/off per environment. |
| **Chain of Responsibility** | Extraction steps: `DateExtractor → TimeExtractor → VenueExtractor → SkillExtractor` | Each step small and testable; easy to reorder or add. |
| **Template Method** | Base `ExtractorBase` with `Parse()` → `Validate()` → `Normalize()` | Shared flow, step-specific logic. |
| **Fallback / Strategy** | `AiExtractor` falls back to `RuleExtractor` | Works when Azure OpenAI is down or over budget. |
| **Observer / Domain Events** | `WalkInPublished`, `DriveMarkedGoing` → send push, update search index | Side effects decoupled from the main action. |
| **Outbox** | Store events in SQL in the same transaction, publish to Service Bus after | No lost messages; no "saved but never notified". |
| **Builder** | `DayPlanBuilder` adds drives, computes order and travel time | Builds a complex object step by step. |
| **Value Object** | `DateRange`, `TimeWindow`, `ExperienceRange`, `GeoPoint`, `Skill` | Validation and equality in one place ("3–6 yrs"). |
| **Result pattern** | `Result<T>` instead of exceptions for expected failures | Clear error handling in the API ("drive expired"). |
| **Options pattern** | `IOptions<AdzunaOptions>`, `IOptions<SearchDefaults>` | Typed configuration (default searches live here). |
| **Cache-Aside** | Day list cached in `HybridCache` / Redis | Fast "today" screen; cache refreshed by events. |
| **Retry / Circuit Breaker** | `Microsoft.Extensions.Http.Resilience` (Polly) on external APIs | Flaky sources don't break ingestion. |
| **MVVM** | MAUI pages (CommunityToolkit.Mvvm) | Testable mobile UI logic. |

---

## 8. Azure services: what each one teaches

| Azure service | Used for | Skill you learn |
|---|---|---|
| **App Service** or **Container Apps** | Host the API (and Blazor web) | Deployment slots, scaling, containers. |
| **Azure SQL Database** | Main data | EF Core migrations, indexes, serverless tier. |
| **Azure Functions** | Ingestion and extraction jobs | Triggers, bindings, isolated worker, Durable Functions (later). |
| **Service Bus** | Queues between pipeline steps | Messaging, dead-letter queues, retries. |
| **Blob Storage** | Raw posts, screenshots, attachments | SDK, SAS tokens, lifecycle rules. |
| **Azure AI Search** | Keyword + filter + geo search | Indexes, analyzers, facets, geo queries. |
| **Azure OpenAI** | Extract fields from messy text; summaries | Prompting, JSON output, token cost control. |
| **Azure Maps** | Geocoding, distance, route for the day plan | Location APIs. |
| **Notification Hubs** | Push to iPhone (APNs) and web | Device registration, templates, tags. |
| **Entra External ID** | User sign-up/sign-in | OAuth 2.0 / OpenID Connect, JWT, scopes. |
| **Key Vault** + **Managed Identity** | Secrets without passwords in code | Zero-secret deployments. |
| **App Configuration** | Feature flags (e.g. enable AI extraction) | Feature management. |
| **Application Insights** | Logs, traces, alerts, dashboards | Observability, KQL queries. |
| **Azure Cache for Redis** (optional) | Shared cache | Distributed caching. |
| **Bicep / azd** | Create everything from code | Infrastructure as code. |
| **GitHub Actions** (with OIDC to Azure) | CI/CD | Secure, password-free pipelines. |

These match the topics of Microsoft's Azure developer learning paths and certification. Check Microsoft Learn for the current exam before you book one.

---

## 9. Domain model

```
WalkInDrive (aggregate root)
 ├─ Id, Title, Company (CompanyId, Name, Domain)
 ├─ Role, Skills: List<Skill>, Experience: ExperienceRange
 ├─ Schedule: DateRange (FromDate, ToDate) + TimeWindow (Start, End)
 ├─ Venue: Address, City, GeoPoint
 ├─ Contact: Name, Phone, Email
 ├─ DocumentsToBring: List<string>, Salary (optional)
 ├─ Source: SourceType, SourceUrl, RawPostId
 ├─ TrustScore, Status (Draft | Published | Expired | Flagged)
 └─ Methods: IsOpenOn(date), Expire(), Flag(reason)  → raises domain events

UserProfile
 ├─ Id, City, HomeLocation, ExperienceYears, Skills
 └─ SavedSearches: List<SavedSearch>   (defaults: ".NET Developer", "Azure .NET Developer")

DayPlan
 ├─ UserId, Date
 └─ Stops: List<PlanStop> (DriveId, PlannedArrival, TravelMinutes, Order)

Attendance
 └─ UserId, DriveId, Status (Going | Attended | Selected | Rejected | NextRound), Notes
```

**Key rule:** "open on a day" = `FromDate <= day <= ToDate` **and** status is Published.

---

## 10. API sketch

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/walkins?date=2026-12-05&q=.NET Developer&q=Azure .NET Developer&city=Chennai&maxKm=15` | Daily list (defaults: today + default searches) |
| GET | `/api/walkins/{id}` | Drive details |
| POST | `/api/walkins/import` | Paste text or link → extracted draft to review |
| GET/PUT | `/api/me/searches` | Saved searches |
| POST | `/api/me/drives/{id}/going` | Mark Going |
| GET | `/api/me/plans/{date}` | Day plan for a date |
| POST | `/api/me/plans/{date}/stops` | Add a drive to the plan (returns order + travel times) |
| PUT | `/api/me/attendance/{driveId}` | Update the outcome after the day |
| POST | `/api/devices` | Register an iPhone for push |

Also: OpenAPI docs (built-in `Microsoft.AspNetCore.OpenApi` + Scalar UI), API versioning, rate limiting, ProblemDetails for errors.

---

## 11. Solution structure

```
WalkInDayPlanner/
├─ src/
│  ├─ WalkIn.Domain/              entities, value objects, domain events (no dependencies)
│  ├─ WalkIn.Application/         CQRS handlers, specs, validators (FluentValidation), interfaces
│  ├─ WalkIn.Infrastructure/      EF Core, repositories, Azure SDK clients, source adapters
│  ├─ WalkIn.Extraction/          extraction chain (rules + Azure OpenAI)
│  ├─ WalkIn.Api/                 ASP.NET Core Minimal API
│  ├─ WalkIn.Functions/           Azure Functions: fetch, extract, expire, digest
│  ├─ WalkIn.UI.Shared/           Razor Class Library: shared Blazor components
│  ├─ WalkIn.Web/                 Blazor Web App
│  ├─ WalkIn.Mobile/              .NET MAUI Blazor Hybrid (iOS)
│  ├─ WalkIn.AppHost/             .NET Aspire orchestration
│  └─ WalkIn.ServiceDefaults/     telemetry, health checks, resilience defaults
├─ tests/
│  ├─ WalkIn.Domain.Tests/
│  ├─ WalkIn.Application.Tests/
│  ├─ WalkIn.Extraction.Tests/    sample walk-in texts → expected fields
│  ├─ WalkIn.Api.IntegrationTests/   (WebApplicationFactory + Testcontainers SQL)
│  ├─ WalkIn.ArchitectureTests/   enforce "Domain has no EF/Azure references"
│  └─ WalkIn.Web.Tests/           bUnit component tests + Playwright end-to-end
├─ infra/                         Bicep modules, azure.yaml (azd)
├─ .github/workflows/             ci.yml, deploy.yml, ios.yml (macOS runner)
└─ docs/                          architecture decisions (ADRs), diagrams
```

---

## 12. Testing plan

| Level | Tool | Example |
|---|---|---|
| Unit (Domain) | xUnit + FluentAssertions alternative (Shouldly) | `DateRange("3–5 Dec").Contains(4 Dec)` is true |
| Unit (Extraction) | xUnit theory with 50+ real walk-in texts | "Walk-in 10 AM to 1 PM" → `TimeWindow(10:00, 13:00)` |
| Application | xUnit + NSubstitute | `GetWalkInsForDay` returns only open, matching drives |
| Integration | WebApplicationFactory + **Testcontainers** (SQL Server) | API returns the right JSON from a real DB |
| Architecture | NetArchTest / ArchUnitNET | Domain must not reference Infrastructure |
| UI components | **bUnit** | Day list shows "No walk-ins" state |
| End-to-end | **Playwright for .NET** | Pick a date → see results → mark Going |
| Load (later) | Azure Load Testing / k6 | "Today" list under 200 ms at 100 users |

---

## 13. Roadmap: build and learn in phases

| Phase | Build | You learn | Effort |
|---|---|---|---|
| **0. Foundations** | Solution skeleton, Clean Architecture projects, Aspire AppHost, GitHub repo + CI | .NET 10 SDK, project references, DI, Aspire | S |
| **1. Domain + local API** | `WalkInDrive` entity, value objects, `GetWalkInsForDay` query with Specifications, EF Core + SQL (local container), seed data | C#, DDD basics, CQRS, Repository, EF Core migrations | M |
| **2. Extraction** | Paste text → rule-based extractor chain → review → save. 50 sample texts as tests | Chain of Responsibility, regex, TDD | M |
| **3. Blazor web app** | Day list with ◀ ▶ date picker, default searches, filters, details page | Blazor components, render modes, forms, state | M |
| **4. First Azure deploy** | Azure SQL + App Service/Container Apps + Key Vault + Managed Identity, via Bicep and GitHub Actions (OIDC) | Azure basics, IaC, CI/CD, secrets | M |
| **5. Auth** | Entra External ID sign-in; saved searches and Going per user | OAuth/OIDC, JWT, authorization policies | M |
| **6. Ingestion pipeline** | Functions: Gmail alert source + Adzuna source → Service Bus → extract → save; Outbox | Functions, Service Bus, Strategy/Adapter, Outbox, resilience | L |
| **7. AI extraction** | Azure OpenAI JSON extraction with rule fallback; confidence score; admin review screen | Azure OpenAI, prompt design, cost control | M |
| **8. Search + maps** | Azure AI Search index (keywords, city, geo distance); Azure Maps geocoding and day-plan routing | Search indexes, geo queries, Maps APIs | M |
| **9. iOS app** | MAUI Blazor Hybrid sharing UI components; location; offline day plan; TestFlight build on macOS runner | MAUI, iOS signing, MVVM | L |
| **10. Notifications** | Reminders + 7 AM digest via Notification Hubs (iOS) and web push | Notification Hubs, APNs, scheduled Functions | M |
| **11. Production polish** | App Insights dashboards and alerts, feature flags, caching, rate limiting, load test | Observability, KQL, performance | M |

**Tip:** after each phase, write a short note in `docs/` on what you learned and why you chose each pattern. Those notes become interview answers.

---

## 14. Costs and accounts

| Need | Option |
|---|---|
| Azure | **Azure free account** (12 months of free services + starting credit) or **Azure for Students** if eligible. Set a **budget alert** on day one. |
| Cheapest choices | Azure SQL **serverless/free offer**, Functions **Consumption/Flex** plan, Container Apps free grant, AI Search **Free** tier, App Service **F1/B1**. |
| Azure OpenAI | Pay per token; use a small model for extraction and cache results. |
| Apple | **Apple Developer Program** (yearly fee) for TestFlight/App Store; not needed for the PWA. |
| Mac for iOS builds | GitHub Actions **macOS runners** (free minutes on public repos) or a cloud Mac. |
| Job APIs | Adzuna and Jooble offer free developer keys. |

Check current prices on the official pricing pages; free tiers change.

---

## 15. Risks and honest limits

- **Data supply is the real challenge.** Start with **your own job-alert emails + pasted posts**. That's enough to build and learn everything. Add API sources after.
- **Respect terms of service.** No scraping of portals that forbid it. Prefer APIs, emails and user-submitted content.
- **Walk-in data goes stale fast.** Expire drives automatically after their last date (timer Function).
- **Fake drives.** Show a trust badge, never collect payments, and let users report drives.
- **Personal data.** HR phone numbers and emails come from public posts; store only what's needed, and add a "report/remove" option.
- **iOS needs macOS.** Plan the Mac/runner step early (Phase 9).

---

## 16. Resume description (STAR)

> **Situation:** Job seekers find walk-in drives across scattered emails, portals and chat groups, with dates and venues buried in free text.
> **Task:** Build a cloud-native web and iOS app that lists walk-in drives for any day, filtered by role and location, and plans the day's visits.
> **Action:** Designed a Clean Architecture .NET 10 solution (CQRS, Specification, Strategy, Outbox); built ingestion with Azure Functions and Service Bus, AI field extraction with Azure OpenAI and a rule-based fallback, search with Azure AI Search and Azure Maps, a Blazor web app and a .NET MAUI iOS app with Notification Hubs reminders. Deployed with Bicep and GitHub Actions using Managed Identity and Key Vault.
> **Result:** *(fill in after building, e.g. "Extracts drive details with X% accuracy across N sources; day list loads in under Y ms.")*

---

**Next step:** confirm the scope, and I'll set up **Phase 0** (solution skeleton, Aspire, CI), then **Phase 1** (domain model and the `GetWalkInsForDay` query) with tests.
