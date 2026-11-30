using ERP.Domain.Constants;
using ERP.Domain.Entities;

namespace ERP.Domain.Repositories;

public interface IProductionOrderRepository
{
    Task<(List<ProductionOrder> Items, int TotalCount)> GetAllAsync(
        ProductionStatus? status,
        int skip,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ProductionOrder?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ProductionOrder order,
        CancellationToken cancellationToken = default);
}
