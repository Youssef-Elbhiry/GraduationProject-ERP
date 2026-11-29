using ERP.Domain.Entities;
using ERP.Domain.Repositories;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Repositories;

public class RawMaterialStockRepository(ErpDbContext context)
    : IRawMaterialStockRepository
{
    public Task<RawMaterialStock?> GetAsync(
        int rawMaterialId,
        int factoryId,
        CancellationToken cancellationToken = default)
    {
        return context.RawMaterialStocks.FirstOrDefaultAsync(
            stock => stock.RawMaterialId == rawMaterialId
                && stock.FactoryId == factoryId,
            cancellationToken);
    }

    public Task<List<RawMaterialStock>> GetByMaterialsAsync(
        IEnumerable<int> rawMaterialIds,
        int factoryId,
        CancellationToken cancellationToken = default)
    {
        return context.RawMaterialStocks
            .Where(stock => stock.FactoryId == factoryId
                && rawMaterialIds.Contains(stock.RawMaterialId))
            .ToListAsync(cancellationToken);
    }

    public Task<List<RawMaterialMovement>> GetMovementsAsync(
        int? rawMaterialId,
        int? factoryId,
        CancellationToken cancellationToken = default)
    {
        var query = context.RawMaterialMovements
            .AsNoTracking()
            .AsQueryable();

        if (rawMaterialId.HasValue)
        {
            query = query.Where(
                movement => movement.RawMaterialId == rawMaterialId.Value);
        }

        if (factoryId.HasValue)
        {
            query = query.Where(movement => movement.FactoryId == factoryId.Value);
        }

        return query
            .OrderByDescending(movement => movement.MovedAt)
            .ThenByDescending(movement => movement.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddMovementAsync(
        RawMaterialMovement movement,
        CancellationToken cancellationToken = default)
    {
        await context.RawMaterialMovements.AddAsync(movement, cancellationToken);
    }
}
