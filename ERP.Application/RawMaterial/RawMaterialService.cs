using ERP.Application.Common;
using ERP.Application.Interfaces;
using ERP.Application.RawMaterial.Dtos;
using ERP.Domain.Entities;
using RawMaterialEntity = ERP.Domain.Entities.RawMaterial;

namespace ERP.Application.RawMaterial;

public class RawMaterialService(IUnitOfWork unitOfWork) : IRawMaterialService
{
    public async Task<OperationResult<RawMaterialDto>> CreateAsync(
        RawMaterialWriteDto dto,
        CancellationToken cancellationToken = default)
    {
        var validationError = Validate(dto);
        if (validationError is not null)
        {
            return new OperationResult<RawMaterialDto>(null, 400, validationError);
        }

        var code = dto.Code.Trim();
        if (await unitOfWork.RawMaterials.CodeExistsAsync(
                code,
                cancellationToken: cancellationToken))
        {
            return new OperationResult<RawMaterialDto>(
                null,
                409,
                "A raw material with this code already exists.");
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(
            cancellationToken);
        var material = new ERP.Domain.Entities.RawMaterial
        {
            Code = code,
            Name = dto.Name.Trim(),
            Unit = dto.Unit.Trim(),
            IsActive = dto.IsActive
        };

        await unitOfWork.RawMaterials.AddAsync(material, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new OperationResult<RawMaterialDto>(ToDto(material));
    }

    public async Task<PagedResult<RawMaterialDto>> GetAllAsync(
        CancellationToken cancellationToken = default,
        PageQuery? pageQuery = null)
    {
        var query = pageQuery ?? new PageQuery();
        var (materials, totalCount) = await unitOfWork.RawMaterials.GetAllAsync(
            query.Skip,
            query.NormalizedPageSize,
            cancellationToken);

        return new PagedResult<RawMaterialDto>(
            materials.Select(ToDto).ToList(),
            query.NormalizedPage,
            query.NormalizedPageSize,
            totalCount);
    }

    public async Task<RawMaterialDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var material = await unitOfWork.RawMaterials.GetByIdAsync(id, cancellationToken);
        return material is null ? null : ToDto(material);
    }

    public async Task<OperationResult<RawMaterialDto>> UpdateAsync(
        int id,
        RawMaterialWriteDto dto,
        CancellationToken cancellationToken = default)
    {
        var validationError = Validate(dto);
        if (validationError is not null)
        {
            return new OperationResult<RawMaterialDto>(null, 400, validationError);
        }

        var material = await unitOfWork.RawMaterials.GetByIdAsync(id, cancellationToken);
        if (material is null)
        {
            return new OperationResult<RawMaterialDto>(
                null,
                404,
                "Raw material not found.");
        }

        var code = dto.Code.Trim();
        if (await unitOfWork.RawMaterials.CodeExistsAsync(
                code,
                id,
                cancellationToken))
        {
            return new OperationResult<RawMaterialDto>(
                null,
                409,
                "A raw material with this code already exists.");
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(
            cancellationToken);

        material.Code = code;
        material.Name = dto.Name.Trim();
        material.Unit = dto.Unit.Trim();
        material.IsActive = dto.IsActive;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new OperationResult<RawMaterialDto>(ToDto(material));
    }

    private static string? Validate(RawMaterialWriteDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Code)
            || dto.Code.Trim().Length > 50
            || string.IsNullOrWhiteSpace(dto.Name)
            || dto.Name.Trim().Length > 150
            || string.IsNullOrWhiteSpace(dto.Unit)
            || dto.Unit.Trim().Length > 30)
        {
            return "Code, name, and unit are required and must fit their maximum lengths.";
        }

        return null;
    }

    private static RawMaterialDto ToDto(RawMaterialEntity material)
    {
        return new RawMaterialDto(
            material.Id,
            material.Code,
            material.Name,
            material.Unit,
            material.IsActive);
    }
}
