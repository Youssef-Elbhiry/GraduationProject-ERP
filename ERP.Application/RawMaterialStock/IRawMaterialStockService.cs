using ERP.Application.Common;
using ERP.Application.RawMaterialStock.Dtos;

namespace ERP.Application.RawMaterialStock;

public interface IRawMaterialStockService
{
    Task<OperationResult<RawMaterialStockDto>> GetAsync(
        int rawMaterialId,
        int factoryId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<RawMaterialStockDto>> GetAllAsync(
        int? rawMaterialId,
        int? factoryId,
        CancellationToken cancellationToken = default,
        PageQuery? pageQuery = null);

    Task<PagedResult<RawMaterialMovementDto>> GetMovementsAsync(
        int? rawMaterialId,
        int? factoryId,
        CancellationToken cancellationToken = default,
        PageQuery? pageQuery = null);

    Task<OperationResult<RawMaterialStockDto>> AdjustAsync(
        RawMaterialStockAdjustmentDto dto,
        string userId,
        CancellationToken cancellationToken = default);
}
