# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with
code in this repository.

## Commands

All commands use `just` (a `justfile`-based task runner) with `nushell` as the
shell.

### Development

```bash
just dev            # Run dev server with hot-reload (dotnet watch on Ozds.Server)
just up             # Start Docker services (PostgreSQL, LDAP, auth, etc.)
just clean          # Reset Docker containers and run all EF migrations + seed data
just prepare        # Full environment setup: dvc pull, restore, build, playwright install
just purge          # Nuclear reset: git clean + prepare + clean
```

### Testing

```bash
just test           # Run all test projects
just test-sln       # dotnet test on the solution
just test-ci        # Run tests excluding Server.Test and Caching.Test (CI mode)
dotnet test test/Ozds.Business.Test/Ozds.Business.Test.csproj  # Run single test project
```

### Code Quality

```bash
just format         # Format everything (justfile, nix, prettier, csharpier)
just format-csharp  # Format C# with csharpier
just lint           # Lint all (prettier, cspell, markdownlint)
just lint-dotnet    # Build with warnings-as-errors
just lint-model     # Check for pending EF migrations across all DbContexts
```

### Database & Migrations

```bash
just migration <args>   # Run Ozds.Migration script
just fake <args>        # Push fake measurements to dev server (push/seed modes)
just dump               # Dump current database to scripts/migrations/current.sql
just rewind             # Teardown + reinitialize Docker containers (destructive)
```

To add a new EF Core migration (use the helper or the full dotnet ef command):

```bash
just migrate Ozds.Data Ozds.Data.Context.DataDbContext <Name>
# or equivalently:
dotnet ef migrations add <Name> \
  --startup-project src/Ozds.Server/Ozds.Server.csproj \
  --project src/Ozds.Data/Ozds.Data.csproj \
  --context Ozds.Data.Context.DataDbContext
```

### Translations

```bash
just translate      # Update hr.xml and en.xml translation files for all model types
```

## Architecture

OZDS is an electricity market management system. The ASP.NET Core server
receives IoT meter data from Raspberry Pi messengers at locations, stores it in
PostgreSQL (with TimescaleDB for time-series), and serves a Blazor web UI.

### Project Structure

**`src/` — main application projects:**

- **`Ozds.Data`** — EF Core data layer. `DataDbContext` defines all tables;
  entities live in `Ozds.Data.Entities`. Uses TimescaleDB hypertables for
  measurements/aggregates. Three separate DbContexts: `DataDbContext`,
  `MessagingDbContext` (MassTransit outbox), `JobsDbContext` (Quartz.NET).
- **`Ozds.Business`** — all business logic. Never references
  `Ozds.Server`/`Ozds.Client`. Services registered in DI. See namespaces below.
- **`Ozds.Server`** — ASP.NET startup project. Only contains API controllers
  (`IotController` for IoT push/poll, `IndexController` for serving the Blazor
  app) and wires up DI. Business logic goes in `Ozds.Business`.
- **`Ozds.Client`** — Blazor Server UI. Pages in `Pages/`, reusable components
  in `Components/`. Pages are thin; logic lives in `Ozds.Business`. State is
  managed via cascading parameters in `State/` (e.g., `LocationState`,
  `TimeState`, `UserState`). Pages inherit `OzdsComponentBase` and inject
  services through `ScopedServices`.
- **`Ozds.Users`** — user management (LDAP/lldap integration).
- **`Ozds.Jobs`** — background jobs via Quartz.NET.
- **`Ozds.Messaging`** — message bus via MassTransit.
- **`Ozds.Iot`** — IoT push/poll contracts and observer events.
- **`Ozds.Assets`** — embedded translation XML files (`hr.xml`, `en.xml`).
- **`Ozds.Document`**, **`Ozds.Report`** — PDF document generation.
- **`Ozds.Email`**, **`Ozds.Caching`**, **`Ozds.Time`**, **`Ozds.Sdk`** —
  support libraries. `Ozds.Time` provides `ClockService` — use it instead of
  `DateTimeOffset.UtcNow` for testability.

**`test/`** — mirrors `src/` structure: `Ozds.Business.Test`, `Ozds.Data.Test`,
`Ozds.Document.Test`, `Ozds.Server.Test`, etc.

**`scripts/`** — developer scripts:

- `Ozds.Fake` — pushes fake meter measurements to dev server from CSV files
  (tracked via DVC).
- `Ozds.Migration` — migration helper script.
- `Ozds.Translation` — updates translation XML files.
- `database/`, `auth/`, `ldap/` — Docker/infrastructure setup scripts.

### Ozds.Business Namespaces

- **`Activation`** — `ModelActivator` creates new model instances via
  `IModelActivator` implementations per model type.
- **`Aggregation`** — upsert logic for measurement aggregates (client-side merge
  before DB upsert, because TimescaleDB continuous aggregates require a paid
  license).
- **`Conversion`** — converters between: DB entities ↔ business models
  (`AgnosticModelEntityConverter`), push requests ↔ measurements, measurements
  → aggregates.
- **`Finance`** — billing: `NetworkUserInvoiceCalculator` →
  `AgnosticNetworkUserCalculationCalculator` →
  `AgnosticCalculationItemCalculator`.
- **`Interceptors`** — EF Core `SaveChanges` interceptors:
  `AggregateCreationInterceptor` (creates aggregates on measurement insert),
  `AuditingInterceptor` (tracks mutations on auditable entities),
  `InvoiceIssuingInterceptor`, `ReadonlyInterceptor`.
- **`Math`** — electrical measure type hierarchy: `TariffMeasure<T>` →
  `DuplexMeasure<T>` → `PhasicMeasure<T>`. Also `SpanningMeasure<T>` and
  `ExpenditureMeasure<T>`. Null, Composite, and concrete subtypes for each.
- **`Models`** — business model classes. Key hierarchies: `AuditableModel`
  (entities with soft delete + audit fields), `EventModel`, `MeasurementModel`
  (IMeasurement), `AggregateModel`, `InvoiceModel`, `CalculationModel`. All
  implement `IValidatableObject`.
- **`Mutations`** — wraps DB write operations (`AuditableMutations`,
  `MeasurementMutations`, `ModelMutations`, etc.).
- **`Queries`** — wraps DB read operations with pagination (`PaginatedList<T>`).
  Uses `Z.EntityFramework.Plus` for dynamic where/orderby clauses.
- **`Authorization`** — capability-based authorization; checks user roles and
  ownership before business operations.
- **`Reactors`** — MassTransit consumers that react to domain events (e.g.,
  measurement inserted, invoice issued).
- **`Analysis`** — time-series analysis and reporting queries over aggregates.

### Agnostic Pattern

Business logic uses an "agnostic" dispatcher pattern: an `AgnosticXxx` class
holds a collection of `IXxx` implementations, picks the right one by calling
`CanXxx(type)`, and delegates. Used throughout Aggregation, Conversion, Finance,
Activation, etc.

### Data Flow: IoT Push

`POST /iot/push/{messengerId}` → `IotController` → publishes `PushEventArgs` →
`AggregateCreationInterceptor` intercepts `SaveChanges` → converts measurements
to three aggregate intervals (QuarterHourly, Daily, Monthly) → client-side merge
→ DB upsert.

### Data Flow: Billing

Operator triggers invoice → `BillingQueries` fetches basis →
`NetworkUserInvoiceCalculator` iterates measurement locations → picks calculator
by tariff type (white/blue/red, medium/low) →
`AgnosticCalculationItemCalculator` calculates line items → saves invoice +
calculations.

### Database

- PostgreSQL with **TimescaleDB** for measurements and aggregates (hypertables).
- Three EF Core DbContexts: `DataDbContext`, `MessagingDbContext`,
  `JobsDbContext`.
- Migrations live in each project's `Migrations/` directory.
- Development seed data in `scripts/migrations/current.sql` and
  `current-hypertables.sql`.

### Authentication

Auth uses **lldap** (LDAP) + **Authelia** (OIDC). Config templates are in
`scripts/ldap/` and `scripts/auth/`. Run `just clean` to regenerate from
templates.

## Key Conventions

- Each namespace in `Ozds.Business` has an `Abstractions/` subfolder with
  interfaces. Consuming code uses the interface, not the implementation.
- Agnostic classes (`AgnosticXxx`) aggregate multiple `IXxx` implementations and
  dispatch by type — add new implementations by registering them in DI.
- Pages in `Ozds.Client` have a matching `.cs` file for non-trivial code-behind,
  keeping `.razor` files focused on markup.
- Pull requests must update `CHANGELOG.md` under the `Unreleased` heading.
