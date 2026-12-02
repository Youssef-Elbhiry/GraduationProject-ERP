using ERP.Domain.Constants;

namespace ERP.Application.Invoice.Dtos;

public class CreateInvoiceDto
{
    public int SalesOrderId { get; set; }
}

public class CreatePaymentDto
{
    public PaymentMethod Method { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaidAt { get; set; }
    public string? Reference { get; set; }
}

public class InvoiceLineDto
{
    public int ProductId { get; set; }
    public decimal Qty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

public class InvoiceDto
{
    public int Id { get; set; }
    public string? InvoiceNo { get; set; }
    public int SalesOrderId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? IssueDate { get; set; }
    public DateTime? DueDate { get; set; }
    public string CustomerUserId { get; set; } = string.Empty;
    public List<InvoiceLineDto> Lines { get; set; } = new();
    public decimal Total { get; set; }
    public decimal AmountPaid { get; set; }
    public decimal Balance { get; set; }
    public string PaymentState { get; set; } = string.Empty;
}

public class PaymentDto
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public string Method { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime PaidAt { get; set; }
    public string? Reference { get; set; }
    public string RecordedByUserId { get; set; } = string.Empty;
}

public class CustomerStatementDto
{
    public string CustomerUserId { get; set; } = string.Empty;
    public List<InvoiceDto> Invoices { get; set; } = new();
    public decimal OpenBalance { get; set; }
}
