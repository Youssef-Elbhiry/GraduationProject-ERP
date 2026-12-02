using ERP.Domain.Entities;

namespace ERP.Domain.Repositories;

public interface IBomRepository
{
    Task<List<BomLine>> GetByProductIdAsync(
        int productId,
        CancellationToken cancellationToken = default);

    Task ReplaceAsync(
        int productId,
        IEnumerable<BomLine> lines,
        CancellationToken cancellationToken = default);
}
