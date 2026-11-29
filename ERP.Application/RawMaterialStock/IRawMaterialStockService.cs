using ERP.Application.Common;
using ERP.Application.RawMaterialStock.Dtos;

namespace ERP.Application.RawMaterialStock;

public interface IRawMaterialStockService
{
    Task<OperationResult<RawMaterialStockDto>> GetAsync(
        int rawMaterialId,
        int factoryId,
        CancellationToken cancellationToken = default);

    Task<List<RawMaterialMovementDto>> GetMovementsAsync(
        int? rawMaterialId,
        int? factoryId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<RawMaterialStockDto>> AdjustAsync(
        RawMaterialStockAdjustmentDto dto,
        string userId,
        CancellationToken cancellationToken = default);
}
