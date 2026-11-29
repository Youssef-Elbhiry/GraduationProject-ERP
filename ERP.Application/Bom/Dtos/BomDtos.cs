using System.ComponentModel.DataAnnotations;

namespace ERP.Application.Bom.Dtos;

public class BomLineInputDto
{
    [Range(1, int.MaxValue)]
    public int RawMaterialId { get; set; }

    [Range(typeof(decimal), "0.0001", "79228162514264337593543950335")]
    public decimal QtyPerUnit { get; set; }
}

public record BomLineDto(
    int ProductId,
    int RawMaterialId,
    string RawMaterialCode,
    string RawMaterialName,
    string Unit,
    decimal QtyPerUnit);
