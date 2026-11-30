using ERP.Application.Common;
using ERP.Application.Invoice.Dtos;
using ERP.Domain.Constants;

namespace ERP.Application.Invoice;

public interface IInvoiceService
{
    Task<OperationResult<InvoiceDto>> CreateAsync(
        CreateInvoiceDto dto,
        string userId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<InvoiceDto>> IssueAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<List<InvoiceDto>> GetAllAsync(
        string? customerUserId,
        InvoiceStatus? status,
        CancellationToken cancellationToken = default);

    Task<InvoiceDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<InvoiceDto?> GetMyInvoiceAsync(
        int id,
        string customerUserId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<PaymentDto>> RecordPaymentAsync(
        int invoiceId,
        CreatePaymentDto dto,
        string userId,
        CancellationToken cancellationToken = default);

    Task<List<PaymentDto>?> GetPaymentsAsync(
        int invoiceId,
        CancellationToken cancellationToken = default);

    Task<CustomerStatementDto> GetStatementAsync(
        string customerUserId,
        CancellationToken cancellationToken = default);
}
