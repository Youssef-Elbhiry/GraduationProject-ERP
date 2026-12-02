using System.Security.Claims;
using ERP.Application.ProductionOrder;
using ERP.Application.ProductionOrder.Dtos;
using ERP.Application.Common;
using ERP.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

[ApiController]
[Route("api/production-orders")]
[Authorize(Roles = UserRole.Warehouse)]
public class ProductionOrderController(IProductionOrderService service)
    : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        ProductionOrderCreateDto dto,
        CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(dto, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, result.Error);
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Value!.Id },
            result.Value);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] ProductionStatus? status,
        [FromQuery] PageQuery pageQuery,
        CancellationToken cancellationToken)
    {
        var orders = await service.GetAllAsync(
            status,
            cancellationToken,
            pageQuery);
        return Ok(orders);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var order = await service.GetByIdAsync(id, cancellationToken);
        if (order is null)
        {
            return NotFound("Production order not found.");
        }

        return Ok(order);
    }

    [HttpPost("{id:int}/complete")]
    public async Task<IActionResult> Complete(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await service.CompleteAsync(id, userId, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await service.CancelAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }
}
