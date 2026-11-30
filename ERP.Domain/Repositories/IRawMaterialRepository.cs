using ERP.Domain.Entities;

namespace ERP.Domain.Repositories;

public interface IRawMaterialRepository
{
    Task<(List<RawMaterial> Items, int TotalCount)> GetAllAsync(
        int skip,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<RawMaterial?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<List<RawMaterial>> GetByIdsAsync(
        IEnumerable<int> ids,
        CancellationToken cancellationToken = default);

    Task<bool> CodeExistsAsync(
        string code,
        int? exceptId = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        RawMaterial material,
        CancellationToken cancellationToken = default);
}
