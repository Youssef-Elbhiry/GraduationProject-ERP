using ERP.Application.Common;
using ERP.Application.Interfaces;
using ERP.Application.RawMaterialStock.Dtos;
using ERP.Domain.Constants;
using ERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using RawMaterialStockEntity = ERP.Domain.Entities.RawMaterialStock;

namespace ERP.Application.RawMaterialStock;

public class RawMaterialStockService(IUnitOfWork unitOfWork)
    : IRawMaterialStockService
{
    public async Task<OperationResult<RawMaterialStockDto>> GetAsync(
        int rawMaterialId,
        int factoryId,
        CancellationToken cancellationToken = default)
    {
        if (rawMaterialId <= 0 || factoryId <= 0)
        {
            return new OperationResult<RawMaterialStockDto>(
                null,
                400,
                "rawMaterialId and factoryId must be greater than zero.");
        }

        var material = await unitOfWork.RawMaterials.GetByIdAsync(
            rawMaterialId,
            cancellationToken);
        var factory = await unitOfWork.Factories.GetByIdAsync(
            factoryId,
            cancellationToken);

        if (material is null || factory is null)
        {
            return new OperationResult<RawMaterialStockDto>(
                null,
                404,
                "Raw material or factory not found.");
        }

        var stock = await unitOfWork.RawMaterialStocks.GetAsync(
            rawMaterialId,
            factoryId,
            cancellationToken);

        return new OperationResult<RawMaterialStockDto>(
            new RawMaterialStockDto(
                rawMaterialId,
                factoryId,
                stock?.OnHandQty ?? 0m));
    }

    public async Task<List<RawMaterialMovementDto>> GetMovementsAsync(
        int? rawMaterialId,
        int? factoryId,
        CancellationToken cancellationToken = default)
    {
        var movements = await unitOfWork.RawMaterialStocks.GetMovementsAsync(
            rawMaterialId,
            factoryId,
            cancellationToken);

        return movements
            .Select(movement => new RawMaterialMovementDto(
                movement.Id,
                movement.RawMaterialId,
                movement.FactoryId,
                movement.Type,
                movement.QtyChange,
                movement.MovedAt,
                movement.UserId,
                movement.Note,
                movement.ProductionOrderId))
            .ToList();
    }

    public async Task<OperationResult<RawMaterialStockDto>> AdjustAsync(
        RawMaterialStockAdjustmentDto dto,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (dto.RawMaterialId <= 0
            || dto.FactoryId <= 0
            || dto.QtyChange == 0
            || dto.Type is not (RawMaterialMovementType.StockIn
                or RawMaterialMovementType.Adjustment)
            || (dto.Type == RawMaterialMovementType.StockIn && dto.QtyChange < 0))
        {
            return new OperationResult<RawMaterialStockDto>(
                null,
                400,
                "Raw material, factory, and a non-zero StockIn or Adjustment "
                + "quantity are required. StockIn quantity must be positive.");
        }

        var material = await unitOfWork.RawMaterials.GetByIdAsync(
            dto.RawMaterialId,
            cancellationToken);
        var factory = await unitOfWork.Factories.GetByIdAsync(
            dto.FactoryId,
            cancellationToken);

        if (material is null || factory is null)
        {
            return new OperationResult<RawMaterialStockDto>(
                null,
                404,
                "Raw material or factory not found.");
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(
            cancellationToken);
        var stock = await unitOfWork.RawMaterialStocks.GetAsync(
            dto.RawMaterialId,
            dto.FactoryId,
            cancellationToken);

        if (stock is null)
        {
            stock = new RawMaterialStockEntity
            {
                RawMaterialId = dto.RawMaterialId,
                FactoryId = dto.FactoryId,
                RowVersion = Guid.NewGuid().ToByteArray()
            };

            await unitOfWork.Repository<RawMaterialStockEntity>().AddAsync(stock);
        }

        if (stock.OnHandQty + dto.QtyChange < 0)
        {
            return new OperationResult<RawMaterialStockDto>(
                null,
                400,
                "Raw material on-hand stock cannot be negative.");
        }

        stock.OnHandQty += dto.QtyChange;
        stock.RowVersion = Guid.NewGuid().ToByteArray();

        var movement = new RawMaterialMovement
        {
            RawMaterialId = dto.RawMaterialId,
            FactoryId = dto.FactoryId,
            Type = dto.Type,
            QtyChange = dto.QtyChange,
            MovedAt = DateTime.UtcNow,
            UserId = userId,
            Note = dto.Note
        };

        await unitOfWork.RawMaterialStocks.AddMovementAsync(
            movement,
            cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new OperationResult<RawMaterialStockDto>(
                null,
                409,
                "Stock was changed by someone else, please retry");
        }

        return new OperationResult<RawMaterialStockDto>(
            new RawMaterialStockDto(
                dto.RawMaterialId,
                dto.FactoryId,
                stock.OnHandQty));
    }
}
