using ERP.Domain.Constants;

namespace ERP.Domain.Entities;

public class Invoice
{
    public int Id { get; set; }
    public string? InvoiceNo { get; set; }
    public int SalesOrderId { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public DateTime? IssueDate { get; set; }
    public DateTime? DueDate { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;

    public SalesOrder SalesOrder { get; set; } = null!;
    public AppUser CreatedByUser { get; set; } = null!;
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
