# AGENTS.md

OZDS is an electricity market management system built on ASP.NET Core (.NET 10,
C# 13). A Blazor Server UI is served from Ozds.Server. IoT meter data arrives
from Raspberry Pi messengers, is stored in PostgreSQL with TimescaleDB, and is
exposed through business-logic services in Ozds.Business.

No `.cursorrules` or `.github/copilot-instructions.md` exist in this repo.

---

## Commands

All commands use **just** (justfile task runner) with **nushell** as the shell.

### Development

```bash
just dev            # dotnet watch on Ozds.Server (hot-reload)
just up             # Start Docker services (PostgreSQL, LDAP, Authelia, etc.)
just clean          # Reset Docker containers + run all EF migrations + seed data
just prepare        # Full setup: dvc pull, restore, build, playwright install
just purge          # Nuclear reset: git clean + prepare + clean
```

### Running Tests

```bash
just test                    # Run every test project under test/
just test-sln                # dotnet test on the full solution
just test-ci                 # Skips Ozds.Server.Test and Ozds.Caching.Test

# Single test project:
dotnet test test/Ozds.Business.Test/Ozds.Business.Test.csproj

# Filter by class/method name:
dotnet test test/Ozds.Business.Test/Ozds.Business.Test.csproj \
  --filter FullyQualifiedName~BlackoutNetworkUserCalculationCalculatorTest
```

### Code Quality

```bash
just format          # Format justfile + nix + prettier + csharpier
just format-csharp   # dotnet csharpier format (C# only) — run before every commit
just format-prettier # prettier --write (YAML, JSON, Markdown, etc.)
just lint            # prettier + cspell + markdownlint + lint-dotnet + lint-model
just lint-dotnet     # dotnet build --no-incremental /warnaserror
just lint-spelling   # cspell lint (spell check)
just lint-model      # Check for pending EF migrations across all DbContexts
```

CI runs `just lint` then `just test-ci` on every PR targeting `dev`.

### Database and Migrations

```bash
just migration <args>   # Run Ozds.Migration helper
just fake <args>        # Push fake measurements to a running dev server
just dump               # Dump current DB to scripts/migrations/current.sql
just rewind             # Destructively teardown + reinitialize Docker containers
just rollback           # Rollback Docker DB
just validate           # Validate Docker DB state
```

Add a new EF Core migration for DataDbContext:

```bash
dotnet ef migrations add <Name> \
  --startup-project src/Ozds.Server/Ozds.Server.csproj \
  --project src/Ozds.Data/Ozds.Data.csproj \
  --context Ozds.Data.Context.DataDbContext
```

Or use the `just migrate` wrapper (also runs clean and dump):

```bash
just migrate Ozds.Data Ozds.Data.Context.DataDbContext <MigrationName>
```

Other contexts: `Ozds.Messaging.Context.MessagingDbContext`,
`Ozds.Jobs.Context.JobsDbContext`.

### Other

```bash
just translate   # Regenerate src/Ozds.Assets/Assets/Translations/hr.xml + en.xml
just sdk         # Regenerate NSwag API client from running dev server
```

---

## Project Structure

```text
src/
  Ozds.Assets/      - Embedded translation XML files (hr.xml, en.xml)
  Ozds.Business/    - All business logic (never references Server or Client)
  Ozds.Caching/     - Caching utilities
  Ozds.Client/      - Blazor Server UI (Pages/, Components/)
  Ozds.Data/        - EF Core data layer (DataDbContext, entities, migrations)
  Ozds.Document/    - PDF document generation
  Ozds.Email/       - Email support
  Ozds.Iot/         - IoT push/poll contracts and observer events
  Ozds.Jobs/        - Quartz.NET background jobs
  Ozds.Messaging/   - MassTransit message bus (outbox pattern)
  Ozds.Report/      - Report generation
  Ozds.Sdk/         - Generated NSwag API client
  Ozds.Server/      - ASP.NET startup project (Controllers, Program.cs)
  Ozds.Time/        - Time utilities
  Ozds.Users/       - LDAP/lldap user management

test/
  Ozds.Business.Test/
  Ozds.Caching.Test/
  Ozds.Data.Test/
  Ozds.Document.Test/
  Ozds.Server.Test/
  Ozds.Time.Test/
```

**Key rule**: Ozds.Business must never reference Ozds.Server or Ozds.Client.

---

## Architecture

### Ozds.Business Namespaces

| Namespace     | Purpose                                                                                                                                 |
| ------------- | --------------------------------------------------------------------------------------------------------------------------------------- |
| Activation    | ModelActivator creates new model instances via per-type IModelActivator                                                                 |
| Aggregation   | Client-side merge and DB upsert for measurement aggregates                                                                              |
| Analysis      | Analysis queries and models                                                                                                             |
| Authorization | HMAC-based authorization for IoT push endpoints                                                                                         |
| Buffers       | Buffering abstractions                                                                                                                  |
| Conversion    | DB entities to/from business models, push requests, aggregates                                                                          |
| Finance       | Billing pipeline: calculators for tariff line items and invoices                                                                        |
| Math          | Electrical measure hierarchy: `TariffMeasure<T>`, `DuplexMeasure<T>`, `PhasicMeasure<T>`; `SpanningMeasure<T>`, `ExpenditureMeasure<T>` |
| Models        | AuditableModel, MeasurementModel, AggregateModel, InvoiceModel — all implement IValidatableObject                                       |
| Mutations     | Wraps DB write operations (AuditableMutations, ModelMutations, …)                                                                       |
| Queries       | Wraps DB read operations with pagination (`PaginatedList<T>`)                                                                           |
| Reactors      | Background event reactors (IotPushReactor, …) paired with handler classes                                                               |

### Agnostic Dispatcher Pattern

Per-type implementations are registered as `Transient`; a singleton dispatcher
holds an `IServiceProvider`, calls `GetServices<IXxx>()`, and routes via
`CanXxx(type)`:

```csharp
// Abstractions/IModelEntityConverter.cs
public interface IModelEntityConverter
{
  Type EntityType { get; }
  Type ModelType { get; }
  bool CanConvertToEntity(Type modelType);
  bool CanConvertToModel(Type entityType);
  object ToEntity(object model);
  object ToModel(object entity);
}

// HostExtensions.cs registration — always this two-step pattern:
builder.Services.AddTransientAssignableTo(typeof(IModelEntityConverter));
builder.Services.AddSingleton(typeof(ModelEntityConverter)); // dispatcher
```

`AddTransientAssignableTo` (from `Altibiz.DependencyInjection.Extensions`)
auto-discovers all implementations in the assembly. To add a new meter or tariff
type: implement the interface; no manual registration needed.

### Data Flow: IoT Push

```text
POST /iot/push/{messengerId}
  -> IotController -> PushEventArgs
  -> AggregateCreationInterceptor (SaveChanges)
  -> QuarterHourly / Daily / Monthly aggregate conversion
  -> client-side merge -> DB upsert
```

### Data Flow: Billing

```text
Operator triggers invoice
  -> BillingQueries fetches basis
  -> NetworkUserInvoiceCalculator iterates measurement locations
  -> picks calculator by tariff type (white/blue/red, medium/low)
  -> AgnosticCalculationItemCalculator calculates line items
  -> saves invoice + calculations
```

### Database

- PostgreSQL + TimescaleDB (hypertables for measurements/aggregates).
- Three EF Core DbContexts: `DataDbContext`, `MessagingDbContext` (MassTransit
  outbox), `JobsDbContext` (Quartz.NET).
- Seed data: `scripts/migrations/current.sql` +
  `scripts/migrations/current-hypertables.sql`.

---

## Naming Conventions (C#)

| Concept                      | Convention                 | Example                                               |
| ---------------------------- | -------------------------- | ----------------------------------------------------- |
| EF entities                  | XxxEntity                  | LocationEntity, AbbB2xMeasurementEntity               |
| Business models              | XxxModel                   | LocationModel, AbbB2xMeasurementModel                 |
| Interfaces                   | IXxx                       | IEntity, IAuditableEntity, IQueries                   |
| Agnostic dispatchers         | AgnosticXxx / XxxConverter | ModelEntityConverter                                  |
| Entity type configurations   | XxxEntityTypeConfiguration | co-located in same file                               |
| Query service classes        | XxxQueries                 | AuditableQueries, BillingQueries                      |
| Mutation service classes     | XxxMutations               | AuditableMutations, ModelMutations                    |
| Reactors                     | XxxReactor + XxxHandler    | Paired and co-located in same file                    |
| DI registration              | HostExtensions             | `AddOzdsXxx(this IHostApplicationBuilder)`            |
| Blazor pages                 | XxxPage.razor + XxxPage.cs | Partial class for non-trivial logic                   |
| Blazor components            | XxxComponent.razor         | Base class: OzdsXxxComponentBase                      |
| Test classes                 | XxxTest                    | BlackoutNetworkUserCalculationCalculatorTest          |
| DB column names              | snake_case                 | voltage_l1_any_t0_v, abb_b2x_measurements             |
| Physical measure properties  | PropertyName_Unit          | VoltageL1AnyT0_V (+ `#pragma warning disable CA1707`) |
| Private EF FK backing fields | \_camelCaseId              | \_blueLowNetworkUserCatalogueId                       |

---

## Code Style

Target: .NET 10, C# 13, `LangVersion=13`, `Nullable=enable`,
`ImplicitUsings=enable`.

Run `just format-csharp` before committing any C# changes.

### Typical file structure

```csharp
using Some.Namespace;
using AliasName = Other.Namespace.LongClassName; // aliases at top when needed

namespace Ozds.Business.Queries;

public class FooQueries(IBar bar, IBaz baz) : IQueries  // primary constructors
{
  public async Task<FooModel?> ReadById(
    string id,
    CancellationToken cancellationToken
  )
  {
    // ...
  }
}
```

### C# Rules (from .editorconfig)

- `var` always — `csharp_style_var_for_built_in_types = true`
- Braces always required — `csharp_prefer_braces = true`
- File-scoped namespaces — `csharp_style_namespace_declarations = file_scoped`
- Block bodies for methods, constructors, local functions, accessors
- Attributes on their own line
- Type constraints on a new line
- Long parameter lists chopped (`csharp_wrap_parameters_style = chop_if_long`)
- Collection initializer expressions disabled
- LF line endings, UTF-8, 2-space indent, 80-char max line, final newline

### Suppressed Diagnostics (do not re-enable)

- StyleCop: SA1200, SA1101, SA1202–SA1204, SA1649, SA1402, SA1309, SA1313,
  SA0001, SA1633, SA1122, and most formatting rules.
- SonarAnalyzer: S4144, S101, S1199, S6967, S4136, S3358, S3246, S6602, S6608,
  S1135, S1134.
- IDE0058, CA1848.

---

## EF Entity Patterns

FK backing fields use `private long _camelCaseId` with a string-typed public
property (IDs are strings in the business layer but longs in DB):

```csharp
public class LocationEntity : TrackableEntity
{
  private long _blueLowNetworkUserCatalogueId;

  // Public string property wraps the long backing field
  public string BlueLowNetworkUserCatalogueId
  {
    get { return _blueLowNetworkUserCatalogueId.ToString(); }
    set { _blueLowNetworkUserCatalogueId = long.Parse(value); }
  }

  public virtual BlueLowNetworkUserCatalogueEntity BlueLowNetworkUserCatalogue
  { get; set; } = default!;
}

// EntityTypeConfiguration is co-located in the same file (SA1402 disabled)
public class LocationEntityTypeConfiguration
  : EntityTypeConfiguration<LocationEntity>
{
  public override void Configure(EntityTypeBuilder<LocationEntity> builder)
  {
    // Use backing field name string, NOT nameof:
    builder
      .HasOne(nameof(LocationEntity.BlueLowNetworkUserCatalogue))
      .WithMany(nameof(BlueLowNetworkUserCatalogueEntity.Locations))
      .HasForeignKey("_blueLowNetworkUserCatalogueId");

    // Ignore string proxy, map the backing field to snake_case column:
    builder.Ignore(nameof(LocationEntity.BlueLowNetworkUserCatalogueId));
    builder
      .Property("_blueLowNetworkUserCatalogueId")
      .HasColumnName("blue_low_catalogue_id");
  }
}
```

---

## Dependency Injection Patterns

- **Transient**: per-type implementations (converters, calculators, activators)
- **Singleton**: agnostic dispatcher classes, publishers, naming conventions
- **Scoped**: mutations, queries, reactors, handlers

```csharp
// Module registration pattern (src/Ozds.Business/Extensions/HostExtensions.cs)
public static IHostApplicationBuilder AddOzdsBusiness(
  this IHostApplicationBuilder builder
)
{
  // per-type implementations auto-discovered:
  builder.Services.AddTransientAssignableTo(typeof(IModelEntityConverter));
  // singleton dispatcher wrapping them:
  builder.Services.AddSingleton(typeof(ModelEntityConverter));

  // Scoped services registered directly:
  builder.Services.AddScoped<AuditableQueries>();
  return builder;
}
```

Blazor uses `[Inject]` and `[CascadingParameter]`; component code-behind
resolves scoped services lazily via `ScopedServices.GetRequiredService<T>()`.

Reactors create a DI scope per invocation: `factory.CreateAsyncScope()` →
`scope.ServiceProvider.GetRequiredService<T>()`.

---

## Error Handling Patterns

- Impossible state: `throw new InvalidOperationException(...)`
- Unhandled enum: `throw new ArgumentOutOfRangeException(nameof(...))`
- Validation: models implement `IValidatableObject`; collect into
  `List<ValidationResult>` — never throw.
- Background services: `try/catch (Exception ex)` + `logger.LogError(ex, ...)`
  and swallow; catch `OperationCanceledException` separately.
- Null guards: early-return `if (x is null) { return; }`
- Null-coalescing throw: `x ?? throw new InvalidOperationException(...)`

---

## Testing

### Framework

| Library                           | Purpose                                                                      |
| --------------------------------- | ---------------------------------------------------------------------------- |
| TUnit                             | `[Test]`, `[Before/After(HookType.Test)]`, `[MethodDataSource(nameof(...))]` |
| FluentAssertions                  | `.Should().Be(...)` etc.                                                     |
| Moq                               | `new Mock<T>(MockBehavior.Loose, ...)`                                       |
| AutoFixture + AutoFixture.AutoMoq | `new Fixture().Customize(...).Build<T>().CreateMany(n)`                      |
| Bogus                             | Realistic fake data                                                          |
| Testcontainers                    | Integration tests spin up a real PostgreSQL container                        |

All test framework namespaces (TUnit, Moq, FluentAssertions, Bogus, AutoFixture,
AutoFixture.Kernel, AutoFixture.AutoMoq, plus the project's `Fixtures`
namespace) are globally imported via `test/Directory.Build.props` — **no using
statements needed** for them.

### Typical test structure

```csharp
// No using needed for TUnit / AutoFixture / FluentAssertions
using Ozds.Business.Finance.Implementations;
using Ozds.Business.Models;

namespace Ozds.Business.Test.Finance;

public class FooCalculatorTest
{
  // Static data source — use TypeRelay to resolve abstract types:
  public static IEnumerable<FooModel> TestData() =>
    new Fixture()
      .Customize(
        new TypeRelay(typeof(IAggregate), typeof(AbbB2xAggregateModel))
          .ToCustomization()
      )
      .Build<FooModel>()
      .CreateMany(Constants.DefaultFuzzCount);

  [Test]
  [MethodDataSource(nameof(TestData))]
  public void CalculatesCorrectly(FooModel model)
  {
    var sut = new FooCalculator();
    var result = sut.Calculate(model);
    result.Should().BeGreaterThan(0);
  }
}
```

### Base Classes

- `OzdsBusinessHostTestBase` — lazy singleton host; use when the full DI
  container is needed (integration tests).
- `OzdsDataTestBase` — spins up a Testcontainers PostgreSQL instance per test
  using `[Before/After(HookType.Test)]` hooks.

---

## Blazor / Client Conventions

- `.razor` files contain only markup; non-trivial logic lives in a paired `.cs`
  partial class.
- Base component hierarchy: `DisposableComponentBase` → `OzdsComponentBase`
  (split across partial files for localization, culture, time, scope,
  navigation) → `OzdsModelPageComponentBase<T>` →
  `OzdsIdentifiableModelPageComponentBase<T>`.
- Use `Translate(string)`, `Translate(Type)`, or
  `Translate(Type, string member)` for all user-facing strings.
- A `CancellationToken` property is available on every base component.
- Resolve scoped services lazily in `.cs` files:
  `ScopedServices.GetRequiredService<LocalizationQueries>()`.

---

## Key Conventions Summary

1. Every namespace in Ozds.Business has an `Abstractions/` subfolder. Consuming
   code always depends on the interface, never the concrete type.
2. Adding a new meter/tariff type: implement the relevant `IXxx` interface;
   `AddTransientAssignableTo` picks it up automatically.
3. `AddTransientAssignableTo` (per-type) is always paired with `AddSingleton`
   (dispatcher) in `HostExtensions.cs`.
4. EF FK backing fields use `private long _fieldName`; the public string
   property wraps it; `EntityTypeConfiguration` maps the backing field directly.
5. Blazor pages are thin; all business logic goes in Ozds.Business.
6. Ozds.Business must never reference Ozds.Server or Ozds.Client.
7. Multiple types per file are permitted (SA1402 disabled) — entity type
   configurations are co-located with their entity class.
8. Every pull request must update `CHANGELOG.md` under the `## Unreleased`
   heading, following Keep a Changelog format (Added / Changed / Removed).
