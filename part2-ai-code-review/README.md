# Part 2: AI code review and workflow

| File | What it is |
|---|---|
| [`prompt.md`](prompt.md) | The exact prompt I sent to the AI assistant |
| [`raw-ai-output.md`](raw-ai-output.md) | The AI's response, unedited |
| [`OrderQueries.cs`](OrderQueries.cs) | My final, production-ready version |

## Original code

```csharp
public async Task<List<Order>> GetOrdersWithTotalAsync() {
    var orders = await _context.Orders.ToListAsync();
    foreach (var order in orders)
    {
        order.Total = order.Items.Sum(i => i.Price * i.Quantity);
    }
    return orders;
}
```

## Issues found

### Performance

| # | Issue | Runtime effect |
|---|---|---|
| P1 | **Unbounded query:** `Orders.ToListAsync()` has no filter or paging | `SELECT * FROM Orders`. Memory and latency grow with the table, and one call can exhaust the App Service instance. |
| P2 | **`Items` is never loaded** (no `Include` or projection) | With lazy loading: **N+1** (one query per order, run synchronously). Without it: `Total` is silently `0` (empty list) or `Sum` throws (null list). |
| P3 | **Aggregation runs in memory** | Even with `Include`, every order line is sent over the network to compute one number that SQL could return with `SUM`. |
| P4 | **Change tracking on a read-only query** | Every entity is snapshotted in the change tracker, wasting CPU and memory. |

### Architectural

| # | Issue | Why it matters |
|---|---|---|
| A1 | **EF entities returned to callers** | Couples the API contract to the schema, risks serialisation cycles through navigations, and can leak internal columns. |
| A2 | **Computed value written onto the entity** (`order.Total = …`) | Mixes read-model logic into the domain entity. A later `SaveChanges` in the same scope could persist it if `Total` is ever mapped. |
| A3 | **No `CancellationToken`** | If the client disconnects, the SQL query still runs to completion. |
| A4 | **Data access sits directly in the caller, returning a mutable `List<T>`** | Hard to test or replace, and the contract doesn't say the result is read-only. |

## Final version (summary)

See [`OrderQueries.cs`](OrderQueries.cs).

```csharp
var items = await orders
    .OrderBy(o => o.Id)
    .Skip((page - 1) * pageSize)
    .Take(pageSize)                                         // clamped to 1..100
    .Select(o => new OrderSummaryDto(o.Id, o.Items.Sum(i => i.Price * i.Quantity)))
    .ToListAsync(cancellationToken);
```

- **One SQL round trip per page.** The total is a correlated `SUM` subquery, which EF Core wraps in `COALESCE(…, 0)`. This fixes P1, P2 and P3.
- **`AsNoTracking`, a projection into an immutable `record` DTO, and no mutation of entities.** This fixes P4, A1 and A2.
- **A required `CancellationToken`**, bound to `HttpContext.RequestAborted` in the endpoint. This fixes A3.
- **Behind an `IOrderQueries` read-side interface**, returning `PagedResult<T>` with `IReadOnlyList<T>`. This fixes A4.

## 3-bullet diff: raw AI output → final

- **Made pagination mandatory, not a recommendation.** The AI's rewrite fixed N+1, but it still returned every order in the table and only *suggested* paging at the end, so P1 (the biggest production risk) was still there. I added `page`/`pageSize` parameters clamped to a maximum of 100, a stable `OrderBy(o => o.Id)` before `Skip`/`Take` so pages are deterministic, and a `PagedResult<T>` with `TotalCount` so clients can page.
- **Replaced the mutable `OrderDto` class and the direct `DbContext` access with an immutable `record` behind `IOrderQueries`.** The AI kept a settable class and the old name `GetOrdersWithTotalAsync`, which suggests full orders are returned. I renamed it to `GetOrderSummariesAsync`, made the DTO a positional `record`, returned `IReadOnlyList<T>`, and put the query behind an interface registered as scoped. Endpoints then depend on an abstraction that can be faked in tests, not on EF Core.
- **Made the `CancellationToken` required and connected it end to end.** The AI used `CancellationToken cancellationToken = default`, which lets callers silently skip it, so the original A3 problem could come back. A required parameter forces every caller to pass one, and the minimal-API wiring binds it to `RequestAborted`, so an abandoned HTTP request cancels the SQL command. I also added the supporting `HasPrecision(18, 2)` and `OrderItems(OrderId)` index configuration as comments.
