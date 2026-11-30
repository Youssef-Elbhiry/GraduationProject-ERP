using ERP.Domain.Entities;

namespace ERP.Domain.Repositories;

public interface IPaymentRepository
{
    Task<(List<Payment> Items, int TotalCount)> GetByInvoiceIdAsync(
        int invoiceId,
        int skip,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<decimal> GetTotalByInvoiceIdAsync(
        int invoiceId,
        CancellationToken cancellationToken = default);

    Task<bool> HasAnyByInvoiceIdAsync(
        int invoiceId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Payment payment,
        CancellationToken cancellationToken = default);
}
