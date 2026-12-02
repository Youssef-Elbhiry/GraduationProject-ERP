using ERP.Application.RawMaterial;
using ERP.Application.RawMaterial.Dtos;
using ERP.Application.Common;
using ERP.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

[ApiController]
[Route("api/raw-materials")]
[Authorize(Roles = UserRole.Warehouse)]
public class RawMaterialController(IRawMaterialService service) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        RawMaterialWriteDto dto,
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
        [FromQuery] PageQuery pageQuery,
        CancellationToken cancellationToken)
    {
        var materials = await service.GetAllAsync(
            cancellationToken,
            pageQuery);
        return Ok(materials);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var material = await service.GetByIdAsync(id, cancellationToken);
        if (material is null)
        {
            return NotFound("Raw material not found.");
        }

        return Ok(material);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        RawMaterialWriteDto dto,
        CancellationToken cancellationToken)
    {
        var result = await service.UpdateAsync(id, dto, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }
}
