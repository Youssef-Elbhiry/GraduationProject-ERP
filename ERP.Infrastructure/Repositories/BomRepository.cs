using ERP.Domain.Entities;
using ERP.Domain.Repositories;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Repositories;

public class BomRepository(ErpDbContext context) : IBomRepository
{
    public Task<List<BomLine>> GetByProductIdAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        return context.BomLines
            .AsNoTracking()
            .Include(line => line.RawMaterial)
            .Where(line => line.ProductId == productId)
            .OrderBy(line => line.RawMaterialId)
            .ToListAsync(cancellationToken);
    }

    public async Task ReplaceAsync(
        int productId,
        IEnumerable<BomLine> lines,
        CancellationToken cancellationToken = default)
    {
        var existingLines = await context.BomLines
            .Where(line => line.ProductId == productId)
            .ToListAsync(cancellationToken);

        context.BomLines.RemoveRange(existingLines);
        await context.BomLines.AddRangeAsync(lines, cancellationToken);
    }
}
