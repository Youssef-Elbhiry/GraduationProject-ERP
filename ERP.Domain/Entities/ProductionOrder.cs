using ERP.Domain.Constants;

namespace ERP.Domain.Entities;

public class ProductionOrder
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public decimal Qty { get; set; }
    public int FactoryId { get; set; }
    public int? FulfillmentTaskId { get; set; }
    public ProductionStatus Status { get; set; } = ProductionStatus.Pending;
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Product Product { get; set; } = null!;
    public Factory Factory { get; set; } = null!;
    public FulfillmentTask? FulfillmentTask { get; set; }
}
