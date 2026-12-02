using ERP.Domain.Constants;
using ERP.Domain.Entities;
using ERP.Domain.Repositories;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Repositories;

public class ProductionOrderRepository(ErpDbContext context)
    : IProductionOrderRepository
{
    public async Task<(List<ProductionOrder> Items, int TotalCount)> GetAllAsync(
        ProductionStatus? status,
        int skip,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.ProductionOrders
            .AsNoTracking()
            .Include(order => order.Product)
            .Include(order => order.Factory)
                .ThenInclude(factory => factory.Warehouse)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(order => order.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var orders = await query
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (orders, totalCount);
    }

    public Task<ProductionOrder?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return context.ProductionOrders
            .Include(order => order.Product)
            .Include(order => order.Factory)
                .ThenInclude(factory => factory.Warehouse)
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
    }

    public async Task AddAsync(
        ProductionOrder order,
        CancellationToken cancellationToken = default)
    {
        await context.ProductionOrders.AddAsync(order, cancellationToken);
    }
}
