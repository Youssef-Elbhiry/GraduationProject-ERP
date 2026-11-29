using ERP.Domain.Constants;

namespace ERP.Domain.Entities;

public class RawMaterialMovement
{
    public int Id { get; set; }
    public int RawMaterialId { get; set; }
    public int FactoryId { get; set; }
    public RawMaterialMovementType Type { get; set; }
    public decimal QtyChange { get; set; }
    public DateTime MovedAt { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string? Note { get; set; }
    public int? ProductionOrderId { get; set; }

    public RawMaterial RawMaterial { get; set; } = null!;
    public Factory Factory { get; set; } = null!;
    public AppUser User { get; set; } = null!;
    public ProductionOrder? ProductionOrder { get; set; }
}
