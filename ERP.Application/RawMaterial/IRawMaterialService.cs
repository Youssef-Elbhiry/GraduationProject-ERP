using ERP.Application.Common;
using ERP.Application.RawMaterial.Dtos;

namespace ERP.Application.RawMaterial;

public interface IRawMaterialService
{
    Task<OperationResult<RawMaterialDto>> CreateAsync(
        RawMaterialWriteDto dto,
        CancellationToken cancellationToken = default);

    Task<List<RawMaterialDto>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<RawMaterialDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<OperationResult<RawMaterialDto>> UpdateAsync(
        int id,
        RawMaterialWriteDto dto,
        CancellationToken cancellationToken = default);
}
