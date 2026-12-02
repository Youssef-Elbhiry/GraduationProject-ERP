using ERP.Application.Bom.Dtos;
using ERP.Application.Common;

namespace ERP.Application.Bom;

public interface IBomService
{
    Task<OperationResult<List<BomLineDto>>> GetAsync(
        int productId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<List<BomLineDto>>> ReplaceAsync(
        int productId,
        IReadOnlyCollection<BomLineInputDto> lines,
        CancellationToken cancellationToken = default);
}
