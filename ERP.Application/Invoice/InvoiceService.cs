using ERP.Application.Common;
using ERP.Application.Interfaces;
using ERP.Application.Invoice.Dtos;
using ERP.Domain.Constants;
using ERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ERP.Application.Invoice;

public class InvoiceService(
    IUnitOfWork unitOfWork,
    IOptions<InvoiceOptions> invoiceOptions) : IInvoiceService
{
    public async Task<OperationResult<InvoiceDto>> CreateAsync(
        CreateInvoiceDto dto,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (dto.SalesOrderId <= 0)
        {
            return Failure<InvoiceDto>(400, "SalesOrderId must be greater than zero.");
        }

        await using var transaction = await unitOfWork.BeginSerializableTransactionAsync(
            cancellationToken);

        var order = await unitOfWork.SalesOrders.GetByIdAsync(
            dto.SalesOrderId,
            cancellationToken);
        if (order is null)
        {
            return Failure<InvoiceDto>(404, "Sales order not found.");
        }

        if (order.FulfillmentTask?.Status != FulfillmentStatus.Done)
        {
            return Failure<InvoiceDto>(
                409,
                "An invoice can only be created after the fulfillment task is Done.");
        }

        var existingInvoice = await unitOfWork.Invoices.GetBySalesOrderIdAsync(
            order.Id,
            cancellationToken);
        if (existingInvoice is not null)
        {
            return Failure<InvoiceDto>(
                409,
                "This sales order already has an invoice.");
        }

        var invoice = new ERP.Domain.Entities.Invoice
        {
            SalesOrderId = order.Id,
            SalesOrder = order,
            Status = InvoiceStatus.Draft,
            CreatedByUserId = userId
        };

        await unitOfWork.Invoices.AddAsync(invoice, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new OperationResult<InvoiceDto>(ToDto(invoice));
    }

    public async Task<OperationResult<InvoiceDto>> IssueAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await unitOfWork.BeginSerializableTransactionAsync(
            cancellationToken);

        var invoice = await unitOfWork.Invoices.GetByIdAsync(id, cancellationToken);
        if (invoice is null)
        {
            return Failure<InvoiceDto>(404, "Invoice not found.");
        }

        if (invoice.Status != InvoiceStatus.Draft)
        {
            return Failure<InvoiceDto>(409, "Only Draft invoices can be issued.");
        }

        if (invoiceOptions.Value.PaymentTermDays < 0)
        {
            return Failure<InvoiceDto>(
                500,
                "Invoice payment term configuration cannot be negative.");
        }

        var issueDate = DateTime.UtcNow;
        invoice.InvoiceNo = $"INV-{issueDate:yyyy}-{invoice.Id:D6}";
        invoice.IssueDate = issueDate;
        invoice.DueDate = issueDate.AddDays(invoiceOptions.Value.PaymentTermDays);
        invoice.Status = InvoiceStatus.Issued;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new OperationResult<InvoiceDto>(ToDto(invoice));
    }

    public async Task<OperationResult<bool?>> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await unitOfWork.BeginSerializableTransactionAsync(
            cancellationToken);

        var currentStatus = await unitOfWork.Invoices.GetStatusByIdAsync(
            id,
            cancellationToken);
        if (currentStatus is null)
        {
            return Failure<bool?>(404, "Invoice not found.");
        }

        if (currentStatus != InvoiceStatus.Draft)
        {
            return Failure<bool?>(409, "Issued invoices cannot be deleted");
        }

        var invoice = await unitOfWork.Invoices.GetByIdAsync(
            id,
            cancellationToken);
        if (invoice is null)
        {
            return Failure<bool?>(404, "Invoice not found.");
        }

        if (await unitOfWork.Payments.HasAnyByInvoiceIdAsync(
                invoice.Id,
                cancellationToken))
        {
            return Failure<bool?>(
                409,
                "Invoices with payments cannot be deleted.");
        }

        unitOfWork.Invoices.Remove(invoice);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new OperationResult<bool?>(true);
    }

    public async Task<PagedResult<InvoiceDto>> GetAllAsync(
        string? customerUserId,
        InvoiceStatus? status,
        CancellationToken cancellationToken = default,
        PageQuery? pageQuery = null)
    {
        var query = pageQuery ?? new PageQuery();
        var (invoices, totalCount) = await unitOfWork.Invoices.GetAllAsync(
            customerUserId,
            status,
            query.Skip,
            query.NormalizedPageSize,
            cancellationToken);

        return new PagedResult<InvoiceDto>(
            invoices.Select(ToDto).ToList(),
            query.NormalizedPage,
            query.NormalizedPageSize,
            totalCount);
    }

    public async Task<InvoiceDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var invoice = await unitOfWork.Invoices.GetByIdAsync(id, cancellationToken);
        return invoice is null ? null : ToDto(invoice);
    }

    public async Task<InvoiceDto?> GetMyInvoiceAsync(
        int id,
        string customerUserId,
        CancellationToken cancellationToken = default)
    {
        var invoice = await unitOfWork.Invoices.GetByIdForCustomerAsync(
            id,
            customerUserId,
            cancellationToken);

        return invoice is null ? null : ToDto(invoice);
    }

    public async Task<OperationResult<PaymentDto>> RecordPaymentAsync(
        int invoiceId,
        CreatePaymentDto dto,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (dto.Amount <= 0)
        {
            return Failure<PaymentDto>(400, "Payment amount must be greater than zero.");
        }

        if (!Enum.IsDefined(dto.Method))
        {
            return Failure<PaymentDto>(400, "Payment method is invalid.");
        }

        if (dto.Reference?.Length > 200)
        {
            return Failure<PaymentDto>(400, "Reference must be at most 200 characters.");
        }

        await using var transaction = await unitOfWork.BeginSerializableTransactionAsync(
            cancellationToken);

        var invoice = await unitOfWork.Invoices.GetByIdAsync(
            invoiceId,
            cancellationToken);
        if (invoice is null)
        {
            return Failure<PaymentDto>(404, "Invoice not found.");
        }

        if (invoice.Status != InvoiceStatus.Issued)
        {
            return Failure<PaymentDto>(
                409,
                "Payments can only be recorded for Issued invoices.");
        }

        var total = CalculateTotal(invoice);
        var amountPaid = await unitOfWork.Payments.GetTotalByInvoiceIdAsync(
            invoiceId,
            cancellationToken);
        var balance = total - amountPaid;

        if (dto.Amount > balance)
        {
            return Failure<PaymentDto>(
                409,
                "Payment amount cannot exceed the invoice balance.");
        }

        var payment = new Payment
        {
            InvoiceId = invoice.Id,
            Invoice = invoice,
            Method = dto.Method,
            Amount = dto.Amount,
            PaidAt = dto.PaidAt,
            Reference = string.IsNullOrWhiteSpace(dto.Reference)
                ? null
                : dto.Reference.Trim(),
            RecordedByUserId = userId
        };

        await unitOfWork.Payments.AddAsync(payment, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new OperationResult<PaymentDto>(ToDto(payment));
    }

    public async Task<PagedResult<PaymentDto>?> GetPaymentsAsync(
        int invoiceId,
        CancellationToken cancellationToken = default,
        PageQuery? pageQuery = null)
    {
        if (await unitOfWork.Invoices.GetByIdAsync(invoiceId, cancellationToken) is null)
        {
            return null;
        }

        var query = pageQuery ?? new PageQuery();
        var (payments, totalCount) = await unitOfWork.Payments.GetByInvoiceIdAsync(
            invoiceId,
            query.Skip,
            query.NormalizedPageSize,
            cancellationToken);

        return new PagedResult<PaymentDto>(
            payments.Select(ToDto).ToList(),
            query.NormalizedPage,
            query.NormalizedPageSize,
            totalCount);
    }

    public async Task<CustomerStatementDto> GetStatementAsync(
        string customerUserId,
        CancellationToken cancellationToken = default)
    {
        var invoices = await unitOfWork.Invoices.GetIssuedByCustomerAsync(
            customerUserId,
            cancellationToken);
        var invoiceDtos = invoices
            .Select(ToDto)
            .ToList();

        return new CustomerStatementDto
        {
            CustomerUserId = customerUserId,
            Invoices = invoiceDtos,
            OpenBalance = invoiceDtos.Sum(invoice => invoice.Balance)
        };
    }

    private static InvoiceDto ToDto(ERP.Domain.Entities.Invoice invoice)
    {
        var lines = invoice.SalesOrder.Lines
            .Select(line => new InvoiceLineDto
            {
                ProductId = line.ProductId,
                Qty = line.Qty,
                UnitPrice = line.UnitPrice,
                LineTotal = line.UnitPrice * line.Qty
            })
            .ToList();
        var total = lines.Sum(line => line.LineTotal);
        var amountPaid = invoice.Payments.Sum(payment => payment.Amount);
        var balance = total - amountPaid;

        return new InvoiceDto
        {
            Id = invoice.Id,
            InvoiceNo = invoice.InvoiceNo,
            SalesOrderId = invoice.SalesOrderId,
            Status = invoice.Status.ToString(),
            IssueDate = invoice.IssueDate,
            DueDate = invoice.DueDate,
            CustomerUserId = invoice.SalesOrder.CustomerUserId,
            Lines = lines,
            Total = total,
            AmountPaid = amountPaid,
            Balance = balance,
            PaymentState = CalculatePaymentState(invoice, balance, DateTime.UtcNow)
        };
    }

    private static PaymentDto ToDto(Payment payment)
    {
        return new PaymentDto
        {
            Id = payment.Id,
            InvoiceId = payment.InvoiceId,
            Method = payment.Method.ToString(),
            Amount = payment.Amount,
            PaidAt = payment.PaidAt,
            Reference = payment.Reference,
            RecordedByUserId = payment.RecordedByUserId
        };
    }

    private static decimal CalculateTotal(ERP.Domain.Entities.Invoice invoice)
    {
        return invoice.SalesOrder.Lines.Sum(line => line.UnitPrice * line.Qty);
    }

    private static string CalculatePaymentState(
        ERP.Domain.Entities.Invoice invoice,
        decimal balance,
        DateTime now)
    {
        if (balance <= 0)
        {
            return "Paid";
        }

        if (invoice.Status == InvoiceStatus.Issued
            && invoice.DueDate.HasValue
            && invoice.DueDate.Value.Date < now.Date)
        {
            return "Overdue";
        }

        return invoice.Payments.Count == 0 ? "Unpaid" : "PartiallyPaid";
    }

    private static OperationResult<T> Failure<T>(int statusCode, string error)
    {
        return new OperationResult<T>(default, statusCode, error);
    }
}
