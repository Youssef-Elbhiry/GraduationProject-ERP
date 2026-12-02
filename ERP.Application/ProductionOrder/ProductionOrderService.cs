using ERP.Application.Common;
using ERP.Application.Interfaces;
using ERP.Application.ProductStock;
using ERP.Application.ProductionOrder.Dtos;
using ERP.Domain.Constants;
using ERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using ProductStockEntity = ERP.Domain.Entities.ProductStock;

namespace ERP.Application.ProductionOrder;

public class ProductionOrderService(
    IUnitOfWork unitOfWork,
    IProductStockService productStockService) : IProductionOrderService
{
    public async Task<OperationResult<ProductionOrderDto>> CreateAsync(
        ProductionOrderCreateDto dto,
        CancellationToken cancellationToken = default)
    {
        if (dto.ProductId <= 0 || dto.FactoryId <= 0 || dto.Qty <= 0)
        {
            return new OperationResult<ProductionOrderDto>(
                null,
                400,
                "Product, factory, and a quantity greater than zero are required.");
        }

        var product = await unitOfWork.Repository<Product>()
            .GetAsQuerable()
            .FirstOrDefaultAsync(
                candidate => candidate.Id == dto.ProductId,
                cancellationToken);
        if (product is null)
        {
            return new OperationResult<ProductionOrderDto>(
                null,
                404,
                "Product not found.");
        }

        var bomLines = await unitOfWork.Boms.GetByProductIdAsync(
            dto.ProductId,
            cancellationToken);
        if (bomLines.Count == 0)
        {
            return new OperationResult<ProductionOrderDto>(
                null,
                400,
                "Production requires a product with at least one BOM line.");
        }

        var factory = await unitOfWork.Factories.GetByIdAsync(
            dto.FactoryId,
            cancellationToken);
        if (factory is null)
        {
            return new OperationResult<ProductionOrderDto>(
                null,
                404,
                "Factory not found.");
        }

        if (dto.FulfillmentTaskId.HasValue
            && await unitOfWork.FulfillmentTasks.GetByIdAsync(
                dto.FulfillmentTaskId.Value,
                cancellationToken) is null)
        {
            return new OperationResult<ProductionOrderDto>(
                null,
                400,
                "Fulfillment task not found.");
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(
            cancellationToken);
        var order = new ERP.Domain.Entities.ProductionOrder
        {
            ProductId = dto.ProductId,
            Qty = dto.Qty,
            FactoryId = dto.FactoryId,
            FulfillmentTaskId = dto.FulfillmentTaskId,
            Status = ProductionStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await unitOfWork.ProductionOrders.AddAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var createdOrder = await GetByIdAsync(order.Id, cancellationToken);
        return new OperationResult<ProductionOrderDto>(createdOrder!);
    }

    public async Task<PagedResult<ProductionOrderDto>> GetAllAsync(
        ProductionStatus? status,
        CancellationToken cancellationToken = default,
        PageQuery? pageQuery = null)
    {
        var query = pageQuery ?? new PageQuery();
        var (orders, totalCount) = await unitOfWork.ProductionOrders.GetAllAsync(
            status,
            query.Skip,
            query.NormalizedPageSize,
            cancellationToken);
        var results = new List<ProductionOrderDto>(orders.Count);

        foreach (var order in orders)
        {
            results.Add(await BuildDtoAsync(order, cancellationToken));
        }

        return new PagedResult<ProductionOrderDto>(
            results,
            query.NormalizedPage,
            query.NormalizedPageSize,
            totalCount);
    }

    public async Task<ProductionOrderDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var order = await unitOfWork.ProductionOrders.GetByIdAsync(
            id,
            cancellationToken);
        if (order is null)
        {
            return null;
        }

        return await BuildDtoAsync(order, cancellationToken);
    }

    public async Task<OperationResult<ProductionOrderDto>> CompleteAsync(
        int id,
        string userId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await unitOfWork.BeginSerializableTransactionAsync(
            cancellationToken);
        var order = await unitOfWork.ProductionOrders.GetByIdAsync(
            id,
            cancellationToken);

        if (order is null)
        {
            return new OperationResult<ProductionOrderDto>(
                null,
                404,
                "Production order not found.");
        }

        if (order.Status != ProductionStatus.Pending)
        {
            return new OperationResult<ProductionOrderDto>(
                null,
                409,
                "Only Pending production orders can be completed.");
        }

        var bomLines = await unitOfWork.Boms.GetByProductIdAsync(
            order.ProductId,
            cancellationToken);
        if (bomLines.Count == 0)
        {
            return new OperationResult<ProductionOrderDto>(
                null,
                409,
                "The product no longer has BOM lines.");
        }

        var rawMaterialIds = bomLines
            .Select(line => line.RawMaterialId)
            .ToList();
        var stocks = await unitOfWork.RawMaterialStocks.GetByMaterialsAsync(
            rawMaterialIds,
            order.FactoryId,
            cancellationToken);
        var stockByMaterialId = stocks.ToDictionary(stock => stock.RawMaterialId);
        var shortageMessages = new List<string>();

        foreach (var line in bomLines)
        {
            var requiredQty = line.QtyPerUnit * order.Qty;
            var onHandQty = stockByMaterialId.TryGetValue(
                line.RawMaterialId,
                out var stock)
                ? stock.OnHandQty
                : 0m;

            if (onHandQty < requiredQty)
            {
                shortageMessages.Add(
                    $"{line.RawMaterial.Name}: required {requiredQty}, available {onHandQty}");
            }
        }

        if (shortageMessages.Count > 0)
        {
            return new OperationResult<ProductionOrderDto>(
                null,
                409,
                "Insufficient raw material stock. "
                + string.Join("; ", shortageMessages));
        }

        foreach (var line in bomLines)
        {
            var quantity = line.QtyPerUnit * order.Qty;
            var stock = stockByMaterialId[line.RawMaterialId];

            stock.OnHandQty -= quantity;
            stock.RowVersion = Guid.NewGuid().ToByteArray();

            var movement = new RawMaterialMovement
            {
                RawMaterialId = line.RawMaterialId,
                FactoryId = order.FactoryId,
                Type = RawMaterialMovementType.ProductionConsume,
                QtyChange = -quantity,
                MovedAt = DateTime.UtcNow,
                UserId = userId,
                ProductionOrderId = order.Id
            };

            await unitOfWork.RawMaterialStocks.AddMovementAsync(
                movement,
                cancellationToken);
        }

        var productStock = await unitOfWork.ProductStocks.GetAsync(
            order.ProductId,
            order.Factory.WarehouseId,
            cancellationToken);
        if (productStock is null)
        {
            productStock = new ProductStockEntity
            {
                ProductId = order.ProductId,
                WarehouseId = order.Factory.WarehouseId,
                OnHandQty = 0m,
                RowVersion = Guid.NewGuid().ToByteArray()
            };

            await unitOfWork.Repository<ProductStockEntity>().AddAsync(productStock);
        }

        productStock.OnHandQty += order.Qty;
        productStock.RowVersion = Guid.NewGuid().ToByteArray();

        var outputMovement = new ProductStockMovement
        {
            ProductId = order.ProductId,
            WarehouseId = order.Factory.WarehouseId,
            Type = ProductMovementType.ProductionOutput,
            QtyChange = order.Qty,
            MovedAt = DateTime.UtcNow,
            UserId = userId,
            ProductionOrderId = order.Id
        };

        await unitOfWork.ProductStocks.AddMovementAsync(
            outputMovement,
            cancellationToken);

        order.Status = ProductionStatus.Completed;
        order.CompletedAt = DateTime.UtcNow;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await productStockService.RecheckWaitingTasksAsync(
                order.Factory.WarehouseId,
                cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new OperationResult<ProductionOrderDto>(
                null,
                409,
                "Stock was changed by someone else, please retry");
        }

        var completedOrder = await BuildDtoAsync(order, cancellationToken);
        return new OperationResult<ProductionOrderDto>(completedOrder);
    }

    public async Task<OperationResult<ProductionOrderDto>> CancelAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(
            cancellationToken);
        var order = await unitOfWork.ProductionOrders.GetByIdAsync(
            id,
            cancellationToken);

        if (order is null)
        {
            return new OperationResult<ProductionOrderDto>(
                null,
                404,
                "Production order not found.");
        }

        if (order.Status != ProductionStatus.Pending)
        {
            return new OperationResult<ProductionOrderDto>(
                null,
                409,
                "Only Pending production orders can be cancelled.");
        }

        order.Status = ProductionStatus.Cancelled;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new OperationResult<ProductionOrderDto>(
            await BuildDtoAsync(order, cancellationToken));
    }

    private async Task<ProductionOrderDto> BuildDtoAsync(
        ERP.Domain.Entities.ProductionOrder order,
        CancellationToken cancellationToken)
    {
        var bomLines = await unitOfWork.Boms.GetByProductIdAsync(
            order.ProductId,
            cancellationToken);
        var rawMaterialIds = bomLines
            .Select(line => line.RawMaterialId)
            .ToList();
        var stocks = await unitOfWork.RawMaterialStocks.GetByMaterialsAsync(
            rawMaterialIds,
            order.FactoryId,
            cancellationToken);
        var stockByMaterialId = stocks.ToDictionary(stock => stock.RawMaterialId);

        var requirements = bomLines
            .Select(line =>
            {
                var requiredQty = line.QtyPerUnit * order.Qty;
                var onHandQty = stockByMaterialId.TryGetValue(
                    line.RawMaterialId,
                    out var stock)
                    ? stock.OnHandQty
                    : 0m;

                return new ProductionMaterialRequirementDto(
                    line.RawMaterialId,
                    line.RawMaterial.Code,
                    line.RawMaterial.Name,
                    line.RawMaterial.Unit,
                    requiredQty,
                    onHandQty,
                    Math.Max(0m, requiredQty - onHandQty));
            })
            .ToList();

        return new ProductionOrderDto(
            order.Id,
            order.ProductId,
            order.Product.Name,
            order.Qty,
            order.FactoryId,
            order.Factory.Name,
            order.Factory.WarehouseId,
            order.FulfillmentTaskId,
            order.Status.ToString(),
            order.CreatedAt,
            order.CompletedAt,
            requirements);
    }
}
