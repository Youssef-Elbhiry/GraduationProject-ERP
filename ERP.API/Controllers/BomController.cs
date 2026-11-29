using ERP.Application.Bom;
using ERP.Application.Bom.Dtos;
using ERP.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

[ApiController]
[Route("api/products/{productId:int}/bom")]
[Authorize(Roles = UserRole.Warehouse)]
public class BomController(IBomService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        int productId,
        CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(productId, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }

    [HttpPut]
    public async Task<IActionResult> Replace(
        int productId,
        [FromBody] List<BomLineInputDto> lines,
        CancellationToken cancellationToken)
    {
        var result = await service.ReplaceAsync(
            productId,
            lines,
            cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }
}
