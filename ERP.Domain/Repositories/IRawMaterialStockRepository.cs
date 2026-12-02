using ERP.Domain.Entities;

namespace ERP.Domain.Repositories;

public interface IRawMaterialStockRepository
{
    Task<RawMaterialStock?> GetAsync(
        int rawMaterialId,
        int factoryId,
        CancellationToken cancellationToken = default);

    Task<(List<RawMaterialStock> Items, int TotalCount)> GetPageAsync(
        int? rawMaterialId,
        int? factoryId,
        int skip,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<List<RawMaterialStock>> GetByMaterialsAsync(
        IEnumerable<int> rawMaterialIds,
        int factoryId,
        CancellationToken cancellationToken = default);

    Task<(List<RawMaterialMovement> Items, int TotalCount)> GetMovementsAsync(
        int? rawMaterialId,
        int? factoryId,
        int skip,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task AddMovementAsync(
        RawMaterialMovement movement,
        CancellationToken cancellationToken = default);
}
