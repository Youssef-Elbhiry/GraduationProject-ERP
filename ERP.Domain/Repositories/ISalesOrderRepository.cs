using ERP.Domain.Constants;
using ERP.Domain.Entities;

namespace ERP.Domain.Repositories;

public interface ISalesOrderRepository
{
    Task<SalesOrder?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<(List<SalesOrder> Items, int TotalCount)> GetAllAsync(
        string? customerUserId,
        SalesOrderStatus? status,
        bool excludeDraft,
        int skip,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task AddAsync(SalesOrder order, CancellationToken cancellationToken = default);
    void ReplaceLines(SalesOrder order, IEnumerable<SalesOrderLine> lines);
}
