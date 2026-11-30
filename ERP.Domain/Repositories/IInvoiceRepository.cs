using ERP.Domain.Constants;
using ERP.Domain.Entities;

namespace ERP.Domain.Repositories;

public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<Invoice?> GetByIdForCustomerAsync(
        int id,
        string customerUserId,
        CancellationToken cancellationToken = default);

    Task<Invoice?> GetBySalesOrderIdAsync(
        int salesOrderId,
        CancellationToken cancellationToken = default);

    Task<List<Invoice>> GetAllAsync(
        string? customerUserId,
        InvoiceStatus? status,
        CancellationToken cancellationToken = default);

    Task<List<Invoice>> GetIssuedByCustomerAsync(
        string customerUserId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Invoice invoice,
        CancellationToken cancellationToken = default);
}
