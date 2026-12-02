using ERP.Application.Bom.Dtos;
using ERP.Application.Common;
using ERP.Application.Interfaces;
using ERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Application.Bom;

public class BomService(IUnitOfWork unitOfWork) : IBomService
{
    public async Task<OperationResult<List<BomLineDto>>> GetAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        var productExists = await unitOfWork.Repository<Product>()
            .GetAsQuerable()
            .AnyAsync(product => product.Id == productId, cancellationToken);

        if (!productExists)
        {
            return new OperationResult<List<BomLineDto>>(
                null,
                404,
                "Product not found.");
        }

        var lines = await unitOfWork.Boms.GetByProductIdAsync(
            productId,
            cancellationToken);

        return new OperationResult<List<BomLineDto>>(
            lines.Select(ToDto).ToList());
    }

    public async Task<OperationResult<List<BomLineDto>>> ReplaceAsync(
        int productId,
        IReadOnlyCollection<BomLineInputDto> inputLines,
        CancellationToken cancellationToken = default)
    {
        if (productId <= 0)
        {
            return new OperationResult<List<BomLineDto>>(
                null,
                400,
                "ProductId must be greater than zero.");
        }

        if (inputLines.Any(line => line.RawMaterialId <= 0 || line.QtyPerUnit <= 0))
        {
            return new OperationResult<List<BomLineDto>>(
                null,
                400,
                "Each BOM line must have a valid raw material and quantity greater than zero.");
        }

        if (inputLines
            .GroupBy(line => line.RawMaterialId)
            .Any(group => group.Count() > 1))
        {
            return new OperationResult<List<BomLineDto>>(
                null,
                400,
                "A raw material can appear only once in a product BOM.");
        }

        var productExists = await unitOfWork.Repository<Product>()
            .GetAsQuerable()
            .AnyAsync(product => product.Id == productId, cancellationToken);

        if (!productExists)
        {
            return new OperationResult<List<BomLineDto>>(
                null,
                404,
                "Product not found.");
        }

        var rawMaterialIds = inputLines
            .Select(line => line.RawMaterialId)
            .Distinct()
            .ToList();
        var rawMaterials = await unitOfWork.RawMaterials.GetByIdsAsync(
            rawMaterialIds,
            cancellationToken);

        if (rawMaterials.Count != rawMaterialIds.Count
            || rawMaterials.Any(material => !material.IsActive))
        {
            return new OperationResult<List<BomLineDto>>(
                null,
                400,
                "Every BOM raw material must exist and be active.");
        }

        var replacementLines = inputLines
            .Select(line => new BomLine
            {
                ProductId = productId,
                RawMaterialId = line.RawMaterialId,
                QtyPerUnit = line.QtyPerUnit
            })
            .ToList();

        await using var transaction = await unitOfWork.BeginTransactionAsync(
            cancellationToken);
        await unitOfWork.Boms.ReplaceAsync(
            productId,
            replacementLines,
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var savedLines = await unitOfWork.Boms.GetByProductIdAsync(
            productId,
            cancellationToken);

        return new OperationResult<List<BomLineDto>>(
            savedLines.Select(ToDto).ToList());
    }

    private static BomLineDto ToDto(BomLine line)
    {
        return new BomLineDto(
            line.ProductId,
            line.RawMaterialId,
            line.RawMaterial.Code,
            line.RawMaterial.Name,
            line.RawMaterial.Unit,
            line.QtyPerUnit);
    }
}
