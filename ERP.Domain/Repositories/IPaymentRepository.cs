using ERP.Domain.Entities;

namespace ERP.Domain.Repositories;

public interface IPaymentRepository
{
    Task<List<Payment>> GetByInvoiceIdAsync(
        int invoiceId,
        CancellationToken cancellationToken = default);

    Task<decimal> GetTotalByInvoiceIdAsync(
        int invoiceId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Payment payment,
        CancellationToken cancellationToken = default);
}
