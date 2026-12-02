using ERP.Domain.Constants;

namespace ERP.Domain.Entities;

public class Payment
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public PaymentMethod Method { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaidAt { get; set; }
    public string? Reference { get; set; }
    public string RecordedByUserId { get; set; } = string.Empty;

    public Invoice Invoice { get; set; } = null!;
    public AppUser RecordedByUser { get; set; } = null!;
}
