using System.Security.Claims;
using ERP.Application.RawMaterialStock;
using ERP.Application.RawMaterialStock.Dtos;
using ERP.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

[ApiController]
[Route("api/raw-material-stock")]
[Authorize(Roles = UserRole.Warehouse)]
public class RawMaterialStockController(IRawMaterialStockService service)
    : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] int rawMaterialId,
        [FromQuery] int factoryId,
        CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(
            rawMaterialId,
            factoryId,
            cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }

    [HttpGet("movements")]
    public async Task<IActionResult> GetMovements(
        [FromQuery] int? rawMaterialId,
        [FromQuery] int? factoryId,
        CancellationToken cancellationToken)
    {
        var movements = await service.GetMovementsAsync(
            rawMaterialId,
            factoryId,
            cancellationToken);

        return Ok(movements);
    }

    [HttpPost("adjustments")]
    public async Task<IActionResult> Adjust(
        RawMaterialStockAdjustmentDto dto,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await service.AdjustAsync(dto, userId, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }
}
