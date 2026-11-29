using System.ComponentModel.DataAnnotations;
using ERP.Domain.Constants;

namespace ERP.Application.RawMaterialStock.Dtos;

public record RawMaterialStockDto(
    int RawMaterialId,
    int FactoryId,
    decimal OnHandQty);

public class RawMaterialStockAdjustmentDto
{
    [Range(1, int.MaxValue)]
    public int RawMaterialId { get; set; }

    [Range(1, int.MaxValue)]
    public int FactoryId { get; set; }

    public decimal QtyChange { get; set; }

    public RawMaterialMovementType Type { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }
}

public record RawMaterialMovementDto(
    int Id,
    int RawMaterialId,
    int FactoryId,
    RawMaterialMovementType Type,
    decimal QtyChange,
    DateTime MovedAt,
    string UserId,
    string? Note,
    int? ProductionOrderId);
