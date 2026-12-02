using ERP.Application.Common;
using ERP.Application.ProductionOrder.Dtos;
using ERP.Domain.Constants;

namespace ERP.Application.ProductionOrder;

public interface IProductionOrderService
{
    Task<OperationResult<ProductionOrderDto>> CreateAsync(
        ProductionOrderCreateDto dto,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ProductionOrderDto>> GetAllAsync(
        ProductionStatus? status,
        CancellationToken cancellationToken = default,
        PageQuery? pageQuery = null);

    Task<ProductionOrderDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<OperationResult<ProductionOrderDto>> CompleteAsync(
        int id,
        string userId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<ProductionOrderDto>> CancelAsync(
        int id,
        CancellationToken cancellationToken = default);
}
