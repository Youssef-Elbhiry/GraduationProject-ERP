using ERP.Domain.Constants;
using ERP.Domain.Entities;
using ERP.Domain.Repositories;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Repositories;

public class InvoiceRepository(ErpDbContext context) : IInvoiceRepository
{
    public Task<Invoice?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return BaseQuery()
            .FirstOrDefaultAsync(invoice => invoice.Id == id, cancellationToken);
    }

    public Task<Invoice?> GetByIdForCustomerAsync(
        int id,
        string customerUserId,
        CancellationToken cancellationToken = default)
    {
        return BaseQuery()
            .Where(invoice => invoice.Status == InvoiceStatus.Issued)
            .Where(invoice => invoice.SalesOrder.CustomerUserId == customerUserId)
            .FirstOrDefaultAsync(invoice => invoice.Id == id, cancellationToken);
    }

    public Task<Invoice?> GetBySalesOrderIdAsync(
        int salesOrderId,
        CancellationToken cancellationToken = default)
    {
        return BaseQuery()
            .FirstOrDefaultAsync(
                invoice => invoice.SalesOrderId == salesOrderId,
                cancellationToken);
    }

    public Task<List<Invoice>> GetAllAsync(
        string? customerUserId,
        InvoiceStatus? status,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Invoice> query = BaseQuery().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(customerUserId))
        {
            query = query.Where(
                invoice => invoice.SalesOrder.CustomerUserId == customerUserId);
        }

        if (status.HasValue)
        {
            query = query.Where(invoice => invoice.Status == status.Value);
        }

        return query
            .OrderByDescending(invoice => invoice.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<List<Invoice>> GetIssuedByCustomerAsync(
        string customerUserId,
        CancellationToken cancellationToken = default)
    {
        return BaseQuery()
            .AsNoTracking()
            .Where(invoice => invoice.Status == InvoiceStatus.Issued)
            .Where(invoice => invoice.SalesOrder.CustomerUserId == customerUserId)
            .OrderBy(invoice => invoice.IssueDate)
            .ToListAsync(cancellationToken);
    }

    public Task AddAsync(
        Invoice invoice,
        CancellationToken cancellationToken = default)
    {
        return context.Invoices.AddAsync(invoice, cancellationToken).AsTask();
    }

    private IQueryable<Invoice> BaseQuery()
    {
        return context.Invoices
            .Include(invoice => invoice.SalesOrder)
                .ThenInclude(order => order.Lines)
            .Include(invoice => invoice.Payments);
    }
}
