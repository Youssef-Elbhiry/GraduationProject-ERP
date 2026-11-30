using ERP.Domain.Entities;
using ERP.Domain.Repositories;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Repositories;

public class RawMaterialRepository(ErpDbContext context) : IRawMaterialRepository
{
    public async Task<(List<RawMaterial> Items, int TotalCount)> GetAllAsync(
        int skip,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.RawMaterials.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);
        var materials = await query
            .OrderBy(material => material.Name)
            .ThenBy(material => material.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (materials, totalCount);
    }

    public Task<RawMaterial?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return context.RawMaterials
            .FirstOrDefaultAsync(material => material.Id == id, cancellationToken);
    }

    public Task<List<RawMaterial>> GetByIdsAsync(
        IEnumerable<int> ids,
        CancellationToken cancellationToken = default)
    {
        return context.RawMaterials
            .Where(material => ids.Contains(material.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> CodeExistsAsync(
        string code,
        int? exceptId = null,
        CancellationToken cancellationToken = default)
    {
        var query = context.RawMaterials
            .Where(material => material.Code == code);

        if (exceptId.HasValue)
        {
            query = query.Where(material => material.Id != exceptId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public async Task AddAsync(
        RawMaterial material,
        CancellationToken cancellationToken = default)
    {
        await context.RawMaterials.AddAsync(material, cancellationToken);
    }
}
