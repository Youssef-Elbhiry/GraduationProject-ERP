namespace ERP.Domain.Entities;

public class BomLine
{
    public int ProductId { get; set; }
    public int RawMaterialId { get; set; }
    public decimal QtyPerUnit { get; set; }

    public RawMaterial RawMaterial { get; set; } = null!;
}
