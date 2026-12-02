using ERP.Domain.Constants;
using ERP.Domain.Entities;

namespace ERP.Domain.Repositories;

public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<InvoiceStatus?> GetStatusByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<Invoice?> GetByIdForCustomerAsync(
        int id,
        string customerUserId,
        CancellationToken cancellationToken = default);

    Task<Invoice?> GetBySalesOrderIdAsync(
        int salesOrderId,
        CancellationToken cancellationToken = default);

    Task<(List<Invoice> Items, int TotalCount)> GetAllAsync(
        string? customerUserId,
        InvoiceStatus? status,
        int skip,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<List<Invoice>> GetBySalesOrderIdsAsync(
        IEnumerable<int> salesOrderIds,
        CancellationToken cancellationToken = default);

    Task<List<Invoice>> GetIssuedByCustomerAsync(
        string customerUserId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Invoice invoice,
        CancellationToken cancellationToken = default);

    void Remove(Invoice invoice);
}
