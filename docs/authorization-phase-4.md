# Phase 4: scope-aware generic list reads

Phase 4 means making the generic list reads respect the access scope, so they only return rows the signed-in user is allowed to see. These are the `Read` and `ReadByTitle` methods on `IdentifiableQueries`, `TrackableQueries` and `AuditableQueries`, plus `ModelQueries.Read`. Today they return every row of a type.

## Who calls them

- **`Table<T>` without its own data** (`Table.cs:538-627`). This is how the scopes, messengers, registers, API keys, catalogues and validators pages, and the events table on the System page, get their rows. All of those are operator-only.
- **Dropdowns in edit forms** (`Paging.cs:99-169`, used by `OzdsEditComponentBase.razor:320`). Only operators can open edit forms (`MappedMutating.razor:99`/`:153`).
- **Background reactors** (`DataNetworkUserChangeReactor`, `DataMeterChangeReactor`, `DataMessengerChangeReactor`). These run as system, so they're unrestricted.

Every caller today is either an operator or the system, and both are unrestricted, so a filter would change nothing yet. That's why it was postponed.

## When it becomes required

With Location Groups. A group orchestrator isn't an operator, but will need edit forms to manage group users and grants. Those dropdowns would then list every location, network user and measurement location in the system. The same applies to any future `<Table T="...">` that a representative can see.

## What the work involves

**1. One dispatcher in `Ozds.Data/Access`**, next to `AccessibleNetworkUsers`/`AccessibleLocations`:

```csharp
public static IQueryable<object> AccessibleQueryable(
  this DataDbContext context, Type entityType, AccessScope scope)
```

- Unrestricted scope: return `context.GetQueryable(entityType)` unchanged.
- Otherwise, filter the types `ResourceAccess.CanRead` already covers:

| Type | Filter |
|---|---|
| Locations | `_id` in the accessible location IDs |
| Network users | `_id` in the accessible network-user IDs |
| Network-user measurement locations | `_networkUserId` in the accessible network-user IDs |
| Network-user invoices | `_networkUserId` in the accessible network-user IDs |
| Calculations | their invoice ID in the accessible invoices |
| Notifications | the user is a recipient |

- Leave every other type unfiltered, matching `_ => true`. Lists and by-ID checks should follow the same rules, so a row never appears in a list and then fails to open, or the other way round.
- Use the filter form (`context.X.Where(ids.Contains(EF.Property<long>(x, "...")))`), never `Select`/`SelectMany` onto a related table. That's the lesson from the `AnalysisQueries` `Include` bug: it keeps `Include`, sorting and counting in SQL.

**2. Pass the scope into the 6 Data methods** (`Read`/`ReadByTitle` in the three query classes) and `ModelQueries.Read`. Each one swaps `context.GetQueryable<...>(type)` for `context.AccessibleQueryable(type, scope)`.

**3. Business pass-through.** The three Business query classes get `AccessScopeProvider` (they already have `ResourceAccess`) and pass `Current()` down. `Paging.cs` and `Table.cs` don't change.

**4. Tests.** Per-role list counts in `Ozds.Data.Test`.

## The tricky parts

- **Types only known at runtime.** These methods receive the entity type as a `Type`, so the filter can't be an ordinary lambda. You'd need a generic helper called through `MakeGenericMethod` (the same reflection style as `GetQueryable`), or build the `EF.Property` expression by hand.
- **Inheritance (TPH).** A request for `IMeasurementLocation` queries the abstract `MeasurementLocationEntity`, but `_networkUserId` only exists on the network-user subtype. The filter has to narrow to that subtype or handle the column in an inheritance-aware way.
- **Optional cleanup.** `ResourceAccess.CanRead` could reuse the same dispatcher (`AccessibleQueryable(type, scope).Any(PK == id)`), so by-ID and list rules can't drift apart.

**Size:** roughly one new reflection-based method of about 100 lines, about 8 signature changes, and the Business pass-through. There are no UI changes.

## Not part of Phase 4, but also needed for Location Groups

Writes are still only protected by the UI. Apart from invoice issuing, the Business mutation classes don't check who's calling. That's safe today, because only operators see edit controls and Blazor Server runs that check on the server. Delegated admins will need a server-side write check in the mutation layer, with system callers handled explicitly, as your Location Groups notes already say.
