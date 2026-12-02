using ERP.Application.ProductionOrder;
using ERP.Application.ProductionOrder.Dtos;
using ERP.Application.ProductStock;
using ERP.Domain.Constants;
using ERP.Domain.Entities;
using ERP.Infrastructure.Persistence;
using ERP.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Tests;

public class Phase4Tests
{
    [Fact]
    public async Task Completion_with_insufficient_raw_material_changes_nothing()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.AddBomLineAsync(2m);
        await fixture.AddRawMaterialStockAsync(1m);
        var order = await fixture.CreateProductionOrderAsync(1m);

        var result = await fixture.ProductionService.CompleteAsync(
            order.Id,
            fixture.User.Id);

        Assert.Equal(409, result.StatusCode);
        Assert.Equal(
            ProductionStatus.Pending,
            (await fixture.Context.ProductionOrders.SingleAsync()).Status);
        Assert.Equal(
            1m,
            (await fixture.Context.RawMaterialStocks.SingleAsync()).OnHandQty);
        Assert.Empty(await fixture.Context.RawMaterialMovements.ToListAsync());
        Assert.Empty(await fixture.Context.ProductStockMovements.ToListAsync());
        Assert.Empty(await fixture.Context.ProductStocks.ToListAsync());
    }

    [Fact]
    public async Task Completion_consumes_required_material_and_adds_product_to_factory_warehouse()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.AddBomLineAsync(0.5m);
        await fixture.AddRawMaterialStockAsync(10m);
        var order = await fixture.CreateProductionOrderAsync(4m);

        var result = await fixture.ProductionService.CompleteAsync(
            order.Id,
            fixture.User.Id);

        Assert.True(result.Succeeded);
        Assert.Equal("Completed", result.Value!.Status);

        var rawStock = await fixture.Context.RawMaterialStocks.SingleAsync();
        var productStock = await fixture.Context.ProductStocks.SingleAsync();
        var consumeMovement = await fixture.Context.RawMaterialMovements.SingleAsync();
        var outputMovement = await fixture.Context.ProductStockMovements.SingleAsync();

        Assert.Equal(8m, rawStock.OnHandQty);
        Assert.Equal(4m, productStock.OnHandQty);
        Assert.Equal(RawMaterialMovementType.ProductionConsume, consumeMovement.Type);
        Assert.Equal(-2m, consumeMovement.QtyChange);
        Assert.Equal(order.Id, consumeMovement.ProductionOrderId);
        Assert.Equal(ProductMovementType.ProductionOutput, outputMovement.Type);
        Assert.Equal(4m, outputMovement.QtyChange);
        Assert.Equal(fixture.Warehouse.Id, outputMovement.WarehouseId);
        Assert.Equal(order.Id, outputMovement.ProductionOrderId);
    }

    [Fact]
    public async Task Completing_production_makes_waiting_fulfillment_task_ready()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.AddBomLineAsync(1m);
        await fixture.AddRawMaterialStockAsync(5m);
        var task = await fixture.CreateWaitingTaskAsync(5m);
        var order = await fixture.CreateProductionOrderAsync(5m, task.Id);

        var result = await fixture.ProductionService.CompleteAsync(
            order.Id,
            fixture.User.Id);

        Assert.True(result.Succeeded);
        var taskAfterCompletion = await fixture.UnitOfWork.FulfillmentTasks
            .GetByIdAsync(task.Id);
        Assert.Equal(FulfillmentStatus.Ready, taskAfterCompletion!.Status);
        Assert.NotNull(taskAfterCompletion.ReadyAt);
    }

    [Fact]
    public async Task Production_order_is_rejected_when_product_has_no_bom()
    {
        await using var fixture = await Fixture.CreateAsync();

        var result = await fixture.ProductionService.CreateAsync(
            new ProductionOrderCreateDto
            {
                ProductId = fixture.Product.Id,
                Qty = 1m,
                FactoryId = fixture.Factory.Id
            });

        Assert.Equal(400, result.StatusCode);
        Assert.Empty(await fixture.Context.ProductionOrders.ToListAsync());
    }

    private sealed class Fixture(
        SqliteConnection connection,
        ErpDbContext context) : IAsyncDisposable
    {
        public ErpDbContext Context { get; } = context;
        public UnitOfWork UnitOfWork { get; } = new(context);
        public AppUser User { get; private set; } = null!;
        public Product Product { get; private set; } = null!;
        public Warehouse Warehouse { get; private set; } = null!;
        public Factory Factory { get; private set; } = null!;
        public RawMaterial RawMaterial { get; private set; } = null!;
        public ProductionOrderService ProductionService { get; private set; } = null!;
        private Category Category { get; set; } = null!;

        public static async Task<Fixture> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();

            var options = new DbContextOptionsBuilder<ErpDbContext>()
                .UseSqlite(connection)
                .Options;
            var context = new ErpDbContext(options);
            await context.Database.EnsureCreatedAsync();

            var user = new AppUser
            {
                Id = "warehouse-user",
                UserName = "warehouse-user",
                Email = "warehouse@example.com",
                Name = "Warehouse User"
            };
            var category = new Category
            {
                Name = "Test category"
            };
            var warehouse = new Warehouse
            {
                Name = "Factory warehouse"
            };

            context.Users.Add(user);
            context.Categories.Add(category);
            context.Warehouses.Add(warehouse);
            await context.SaveChangesAsync();

            var factory = new Factory
            {
                Name = "Test factory",
                WarehouseId = warehouse.Id,
                IsActive = true
            };
            var product = new Product
            {
                Code = "PH4-PRODUCT",
                Name = "Manufactured product",
                CategoryId = category.Id,
                SalesPrice = 10m,
                CostPrice = 5m,
                ImageUrl = string.Empty,
                IsActive = true
            };
            var rawMaterial = new RawMaterial
            {
                Code = "PH4-RAW",
                Name = "Raw material",
                Unit = "kg",
                IsActive = true
            };

            context.Factories.Add(factory);
            context.Products.Add(product);
            context.RawMaterials.Add(rawMaterial);
            await context.SaveChangesAsync();

            var fixture = new Fixture(connection, context)
            {
                User = user,
                Category = category,
                Warehouse = warehouse,
                Factory = factory,
                Product = product,
                RawMaterial = rawMaterial
            };
            var unitOfWork = fixture.UnitOfWork;
            var productStockService = new ProductStockService(unitOfWork);
            fixture.ProductionService = new ProductionOrderService(
                unitOfWork,
                productStockService);

            return fixture;
        }

        public async Task AddBomLineAsync(decimal quantityPerUnit)
        {
            Context.BomLines.Add(new BomLine
            {
                ProductId = Product.Id,
                RawMaterialId = RawMaterial.Id,
                QtyPerUnit = quantityPerUnit
            });

            await Context.SaveChangesAsync();
        }

        public async Task AddRawMaterialStockAsync(decimal onHandQty)
        {
            Context.RawMaterialStocks.Add(new RawMaterialStock
            {
                RawMaterialId = RawMaterial.Id,
                FactoryId = Factory.Id,
                OnHandQty = onHandQty,
                RowVersion = [1]
            });

            await Context.SaveChangesAsync();
        }

        public async Task<ProductionOrder> CreateProductionOrderAsync(
            decimal quantity,
            int? fulfillmentTaskId = null)
        {
            var result = await ProductionService.CreateAsync(
                new ProductionOrderCreateDto
                {
                    ProductId = Product.Id,
                    Qty = quantity,
                    FactoryId = Factory.Id,
                    FulfillmentTaskId = fulfillmentTaskId
                });

            Assert.True(result.Succeeded);
            return await Context.ProductionOrders
                .SingleAsync(order => order.Id == result.Value!.Id);
        }

        public async Task<FulfillmentTask> CreateWaitingTaskAsync(decimal quantity)
        {
            var address = new CustomerAddress
            {
                CustomerUserId = User.Id,
                Line1 = "Factory Road",
                City = "Cairo"
            };
            Context.CustomerAddresses.Add(address);
            await Context.SaveChangesAsync();

            var salesOrder = new SalesOrder
            {
                OrderNo = $"SO-PH4-{Guid.NewGuid():N}"[..20],
                CustomerUserId = User.Id,
                CreatedByUserId = User.Id,
                ShippingAddressId = address.Id,
                CreatedAt = DateTime.UtcNow,
                ValidUntil = DateTime.UtcNow.AddDays(2),
                Status = SalesOrderStatus.Confirmed
            };
            salesOrder.Lines.Add(new SalesOrderLine
            {
                ProductId = Product.Id,
                Qty = quantity,
                UnitPrice = Product.SalesPrice
            });

            var task = new FulfillmentTask
            {
                SalesOrder = salesOrder,
                WarehouseId = Warehouse.Id,
                Status = FulfillmentStatus.Waiting,
                CreatedAt = DateTime.UtcNow
            };
            Context.FulfillmentTasks.Add(task);
            await Context.SaveChangesAsync();
            return task;
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
