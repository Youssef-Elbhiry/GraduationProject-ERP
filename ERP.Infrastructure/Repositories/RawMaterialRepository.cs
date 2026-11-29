using ERP.Domain.Entities;
using ERP.Domain.Repositories;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Repositories;

public class RawMaterialRepository(ErpDbContext context) : IRawMaterialRepository
{
    public Task<List<RawMaterial>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return context.RawMaterials
            .AsNoTracking()
            .OrderBy(material => material.Name)
            .ThenBy(material => material.Id)
            .ToListAsync(cancellationToken);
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
