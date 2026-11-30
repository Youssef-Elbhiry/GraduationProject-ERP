using ERP.Domain.Entities;
using ERP.Domain.Repositories;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Repositories;

public class PaymentRepository(ErpDbContext context) : IPaymentRepository
{
    public Task<List<Payment>> GetByInvoiceIdAsync(
        int invoiceId,
        CancellationToken cancellationToken = default)
    {
        return context.Payments
            .AsNoTracking()
            .Where(payment => payment.InvoiceId == invoiceId)
            .OrderBy(payment => payment.PaidAt)
            .ThenBy(payment => payment.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<decimal> GetTotalByInvoiceIdAsync(
        int invoiceId,
        CancellationToken cancellationToken = default)
    {
        var total = await context.Payments
            .Where(payment => payment.InvoiceId == invoiceId)
            .SumAsync(payment => (decimal?)payment.Amount, cancellationToken);

        return total ?? 0m;
    }

    public Task AddAsync(
        Payment payment,
        CancellationToken cancellationToken = default)
    {
        return context.Payments.AddAsync(payment, cancellationToken).AsTask();
    }
}
