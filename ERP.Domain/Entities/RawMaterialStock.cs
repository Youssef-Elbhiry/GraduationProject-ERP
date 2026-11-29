namespace ERP.Domain.Entities;

public class RawMaterialStock
{
    public int RawMaterialId { get; set; }
    public int FactoryId { get; set; }
    public decimal OnHandQty { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public RawMaterial RawMaterial { get; set; } = null!;
    public Factory Factory { get; set; } = null!;
}
