using ERP.Domain.Constants;
using ERP.Domain.Entities;

namespace ERP.Domain.Repositories;

public interface IProductionOrderRepository
{
    Task<List<ProductionOrder>> GetAllAsync(
        ProductionStatus? status,
        CancellationToken cancellationToken = default);

    Task<ProductionOrder?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ProductionOrder order,
        CancellationToken cancellationToken = default);
}
