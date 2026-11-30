using ERP.Domain.Entities;
using ERP.Domain.Repositories;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Repositories;

public class PaymentRepository(ErpDbContext context) : IPaymentRepository
{
    public async Task<(List<Payment> Items, int TotalCount)> GetByInvoiceIdAsync(
        int invoiceId,
        int skip,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.Payments
            .AsNoTracking()
            .Where(payment => payment.InvoiceId == invoiceId);
        var totalCount = await query.CountAsync(cancellationToken);
        var payments = await query
            .OrderBy(payment => payment.PaidAt)
            .ThenBy(payment => payment.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (payments, totalCount);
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

    public Task<bool> HasAnyByInvoiceIdAsync(
        int invoiceId,
        CancellationToken cancellationToken = default)
    {
        return context.Payments
            .AnyAsync(
                payment => payment.InvoiceId == invoiceId,
                cancellationToken);
    }

    public Task AddAsync(
        Payment payment,
        CancellationToken cancellationToken = default)
    {
        return context.Payments.AddAsync(payment, cancellationToken).AsTask();
    }
}
