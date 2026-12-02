using ERP.Domain.Constants;
using ERP.Domain.Entities;
using ERP.Domain.Repositories;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Repositories;

public class SalesOrderRepository(ErpDbContext context) : ISalesOrderRepository
{
    public Task<SalesOrder?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return context.SalesOrders
            .Include(order => order.Lines)
            .Include(order => order.CustomerUser)
            .Include(order => order.FulfillmentTask)
                .ThenInclude(task => task!.Shipment)
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
    }

    public async Task<(List<SalesOrder> Items, int TotalCount)> GetAllAsync(
        string? customerUserId,
        SalesOrderStatus? status,
        bool excludeDraft,
        int skip,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<SalesOrder> query = context.SalesOrders
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(customerUserId))
        {
            query = query.Where(order => order.CustomerUserId == customerUserId);
        }

        if (status.HasValue)
        {
            query = query.Where(order => order.Status == status.Value);
        }

        if (excludeDraft)
        {
            query = query.Where(order => order.Status != SalesOrderStatus.Draft);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var orders = await query
            .Include(order => order.Lines)
            .Include(order => order.FulfillmentTask)
                .ThenInclude(task => task!.Shipment)
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (orders, totalCount);
    }

    public async Task AddAsync(SalesOrder order, CancellationToken cancellationToken = default) =>
        await context.SalesOrders.AddAsync(order, cancellationToken);

    public void ReplaceLines(SalesOrder order, IEnumerable<SalesOrderLine> lines)
    {
        context.SalesOrderLines.RemoveRange(order.Lines);
        var replacements = lines.ToList();
        context.SalesOrderLines.AddRange(replacements);
        order.Lines = replacements;
    }
}
