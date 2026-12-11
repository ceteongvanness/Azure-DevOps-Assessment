// Part 2 — production-ready rewrite of GetOrdersWithTotalAsync.
//
// Assumed model (from the prompt): Order { int Id; List<OrderItem> Items; }
//                                  OrderItem { decimal Price; int Quantity; int OrderId; }
// "Total" is a computed read-model value, not a column, and is removed from the Order entity.

using Microsoft.EntityFrameworkCore;

namespace Orders.Application;

/// <summary>Read-only order summary returned to API callers. Immutable; not an EF entity.</summary>
public sealed record OrderSummaryDto(int Id, decimal Total);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

/// <summary>Read-side query abstraction, so endpoints don't depend on DbContext directly.</summary>
public interface IOrderQueries
{
    Task<PagedResult<OrderSummaryDto>> GetOrderSummariesAsync(int page, int pageSize, CancellationToken cancellationToken);
}

public sealed class OrderQueries(OrdersDbContext context) : IOrderQueries
{
    public const int MaxPageSize = 100;

    public async Task<PagedResult<OrderSummaryDto>> GetOrderSummariesAsync(
        int page, int pageSize, CancellationToken cancellationToken)
    {
        // Never trust caller-supplied paging: a missing or huge pageSize would bring back the unbounded read.
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var orders = context.Orders.AsNoTracking();

        var totalCount = await orders.CountAsync(cancellationToken);

        // One SQL statement for the page: the total is computed by the database with a correlated
        // SUM subquery. EF Core wraps it in COALESCE(..., 0), so orders with no items get 0.
        // No entities are materialised and no order lines cross the network.
        var items = await orders
            .OrderBy(o => o.Id) // stable ordering is required for Skip/Take to be deterministic
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderSummaryDto(
                o.Id,
                o.Items.Sum(i => i.Price * i.Quantity)))
            .ToListAsync(cancellationToken);

        return new PagedResult<OrderSummaryDto>(items, page, pageSize, totalCount);
    }
}

// Wiring (Program.cs):
//
//   builder.Services.AddScoped<IOrderQueries, OrderQueries>();
//
//   app.MapGet("/api/orders", (IOrderQueries queries, CancellationToken ct, int page = 1, int pageSize = 25) =>
//       queries.GetOrderSummariesAsync(page, pageSize, ct));
//
// ASP.NET Core binds `ct` to HttpContext.RequestAborted, so a client disconnect cancels the SQL command.
//
// Supporting configuration (OrdersDbContext.OnModelCreating):
//
//   modelBuilder.Entity<OrderItem>().Property(i => i.Price).HasPrecision(18, 2);
//   modelBuilder.Entity<OrderItem>().HasIndex(i => i.OrderId);   // makes the SUM subquery an index seek
