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

    public Task<InvoiceStatus?> GetStatusByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return context.Invoices
            .AsNoTracking()
            .Where(invoice => invoice.Id == id)
            .Select(invoice => (InvoiceStatus?)invoice.Status)
            .FirstOrDefaultAsync(cancellationToken);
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

    public async Task<(List<Invoice> Items, int TotalCount)> GetAllAsync(
        string? customerUserId,
        InvoiceStatus? status,
        int skip,
        int pageSize,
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

        var totalCount = await query.CountAsync(cancellationToken);
        var invoices = await query
            .OrderByDescending(invoice => invoice.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (invoices, totalCount);
    }

    public Task<List<Invoice>> GetBySalesOrderIdsAsync(
        IEnumerable<int> salesOrderIds,
        CancellationToken cancellationToken = default)
    {
        var ids = salesOrderIds.ToList();
        if (ids.Count == 0)
        {
            return Task.FromResult(new List<Invoice>());
        }

        return BaseQuery()
            .AsNoTracking()
            .Where(invoice => ids.Contains(invoice.SalesOrderId))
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

    public void Remove(Invoice invoice)
    {
        context.Invoices.Remove(invoice);
    }

    private IQueryable<Invoice> BaseQuery()
    {
        return context.Invoices
            .Include(invoice => invoice.SalesOrder)
                .ThenInclude(order => order.Lines)
            .Include(invoice => invoice.Payments);
    }
}
