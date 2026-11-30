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

    public async Task<(List<RawMaterialStock> Items, int TotalCount)> GetPageAsync(
        int? rawMaterialId,
        int? factoryId,
        int skip,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.RawMaterialStocks
            .AsNoTracking()
            .AsQueryable();

        if (rawMaterialId.HasValue)
        {
            query = query.Where(stock => stock.RawMaterialId == rawMaterialId.Value);
        }

        if (factoryId.HasValue)
        {
            query = query.Where(stock => stock.FactoryId == factoryId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var stocks = await query
            .OrderBy(stock => stock.FactoryId)
            .ThenBy(stock => stock.RawMaterialId)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (stocks, totalCount);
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

    public async Task<(List<RawMaterialMovement> Items, int TotalCount)> GetMovementsAsync(
        int? rawMaterialId,
        int? factoryId,
        int skip,
        int pageSize,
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

        var totalCount = await query.CountAsync(cancellationToken);
        var movements = await query
            .OrderByDescending(movement => movement.MovedAt)
            .ThenByDescending(movement => movement.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (movements, totalCount);
    }

    public async Task AddMovementAsync(
        RawMaterialMovement movement,
        CancellationToken cancellationToken = default)
    {
        await context.RawMaterialMovements.AddAsync(movement, cancellationToken);
    }
}
