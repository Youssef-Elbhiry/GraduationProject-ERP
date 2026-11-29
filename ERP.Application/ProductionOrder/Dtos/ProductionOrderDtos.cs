using System.ComponentModel.DataAnnotations;

namespace ERP.Application.ProductionOrder.Dtos;

public class ProductionOrderCreateDto
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(typeof(decimal), "0.0001", "79228162514264337593543950335")]
    public decimal Qty { get; set; }

    [Range(1, int.MaxValue)]
    public int FactoryId { get; set; }

    [Range(1, int.MaxValue)]
    public int? FulfillmentTaskId { get; set; }
}

public record ProductionMaterialRequirementDto(
    int RawMaterialId,
    string RawMaterialCode,
    string RawMaterialName,
    string Unit,
    decimal RequiredQty,
    decimal FactoryOnHandQty,
    decimal MissingQty);

public record ProductionOrderDto(
    int Id,
    int ProductId,
    string ProductName,
    decimal Qty,
    int FactoryId,
    string FactoryName,
    int WarehouseId,
    int? FulfillmentTaskId,
    string Status,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    List<ProductionMaterialRequirementDto> RequiredMaterials);
