using ERP.Domain.Entities;

namespace ERP.Domain.Repositories;

public interface IRawMaterialStockRepository
{
    Task<RawMaterialStock?> GetAsync(
        int rawMaterialId,
        int factoryId,
        CancellationToken cancellationToken = default);

    Task<List<RawMaterialStock>> GetByMaterialsAsync(
        IEnumerable<int> rawMaterialIds,
        int factoryId,
        CancellationToken cancellationToken = default);

    Task<List<RawMaterialMovement>> GetMovementsAsync(
        int? rawMaterialId,
        int? factoryId,
        CancellationToken cancellationToken = default);

    Task AddMovementAsync(
        RawMaterialMovement movement,
        CancellationToken cancellationToken = default);
}
