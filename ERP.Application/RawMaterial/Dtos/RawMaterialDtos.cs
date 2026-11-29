using System.ComponentModel.DataAnnotations;

namespace ERP.Application.RawMaterial.Dtos;

public class RawMaterialWriteDto
{
    [Required]
    [StringLength(50)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string Unit { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

public record RawMaterialDto(
    int Id,
    string Code,
    string Name,
    string Unit,
    bool IsActive);
