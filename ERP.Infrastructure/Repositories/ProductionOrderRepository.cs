using ERP.Domain.Constants;
using ERP.Domain.Entities;
using ERP.Domain.Repositories;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Repositories;

public class ProductionOrderRepository(ErpDbContext context)
    : IProductionOrderRepository
{
    public Task<List<ProductionOrder>> GetAllAsync(
        ProductionStatus? status,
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

        return query
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .ToListAsync(cancellationToken);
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
