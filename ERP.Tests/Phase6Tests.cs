using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using ERP.API.Controllers;
using ERP.Application.Invoice;
using ERP.Application.Invoice.Dtos;
using ERP.Application.Common;
using ERP.Application.SalesOrder;
using ERP.Application.SalesOrder.Dtos;
using ERP.Domain.Constants;
using ERP.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using ERP.Infrastructure.Persistence;
using ERP.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ERP.Tests;

public class Phase6Tests
{
    [Fact]
    public async Task Deleting_draft_invoice_removes_it_and_allows_recreation()
    {
        await using var fixture = await Fixture.CreateAsync();
        var invoice = await fixture.CreateInvoiceAsync();

        var deleteResult = await fixture.InvoiceService.DeleteAsync(invoice.Id);

        Assert.True(deleteResult.Succeeded);
        Assert.Null(await fixture.Context.Invoices.FindAsync(invoice.Id));

        var salesOrder = await fixture.CreateSalesOrderService()
            .GetByIdAsync(fixture.SalesOrder.Id);
        Assert.Null(salesOrder!.InvoiceState);

        var createResult = await fixture.InvoiceService.CreateAsync(
            new CreateInvoiceDto { SalesOrderId = fixture.SalesOrder.Id },
            fixture.Accountant.Id);

        Assert.True(createResult.Succeeded);
        Assert.NotEqual(invoice.Id, createResult.Value!.Id);
    }

    [Fact]
    public async Task Deleting_issued_invoice_returns_conflict_without_changes()
    {
        await using var fixture = await Fixture.CreateAsync();
        var invoice = await fixture.CreateInvoiceAsync();
        var issueResult = await fixture.InvoiceService.IssueAsync(invoice.Id);
        Assert.True(issueResult.Succeeded);

        var deleteResult = await fixture.InvoiceService.DeleteAsync(invoice.Id);

        Assert.Equal(409, deleteResult.StatusCode);
        Assert.NotNull(await fixture.Context.Invoices.FindAsync(invoice.Id));
        Assert.Equal(InvoiceStatus.Issued,
            (await fixture.Context.Invoices.FindAsync(invoice.Id))!.Status);
    }

    [Fact]
    public async Task Deleting_nonexistent_invoice_returns_not_found()
    {
        await using var fixture = await Fixture.CreateAsync();

        var deleteResult = await fixture.InvoiceService.DeleteAsync(999);

        Assert.Equal(404, deleteResult.StatusCode);
    }

    [Fact]
    public async Task Draft_invoice_with_payment_is_not_deleted()
    {
        await using var fixture = await Fixture.CreateAsync();
        var invoice = await fixture.CreateInvoiceAsync();
        fixture.Context.Payments.Add(new Payment
        {
            InvoiceId = invoice.Id,
            Method = PaymentMethod.Cash,
            Amount = 1m,
            PaidAt = DateTime.UtcNow,
            RecordedByUserId = fixture.Accountant.Id
        });
        await fixture.Context.SaveChangesAsync();

        var deleteResult = await fixture.InvoiceService.DeleteAsync(invoice.Id);

        Assert.Equal(409, deleteResult.StatusCode);
        Assert.NotNull(await fixture.Context.Invoices.FindAsync(invoice.Id));
        Assert.Single(await fixture.Context.Payments.ToListAsync());
    }

    [Fact]
    public async Task Customer_order_shipment_is_null_before_shipment_and_includes_tracking_details()
    {
        await using var fixture = await Fixture.CreateAsync();
        fixture.SalesOrder.FulfillmentTask!.Status = FulfillmentStatus.Ready;
        await fixture.Context.SaveChangesAsync();
        var controller = fixture.CreateCustomerSalesOrderController();

        var beforeShipmentResult = Assert.IsType<OkObjectResult>(
            await controller.GetMyOrder(fixture.SalesOrder.Id, CancellationToken.None));
        var beforeShipment = Assert.IsType<SalesOrderDto>(beforeShipmentResult.Value);
        Assert.Null(beforeShipment.Shipment);
        Assert.Equal("Ready", beforeShipment.DeliveryState);

        var shippedAt = DateTime.UtcNow;
        var shipment = new Shipment
        {
            ShipmentNo = "SHP-PH6-OWN",
            FulfillmentTaskId = fixture.SalesOrder.FulfillmentTask.Id,
            Carrier = "Carrier A",
            TrackingNo = "TRACK-OWN",
            ShippedAt = shippedAt,
            ShippedByUserId = fixture.Accountant.Id
        };
        fixture.SalesOrder.FulfillmentTask.Status = FulfillmentStatus.Done;
        fixture.Context.Shipments.Add(shipment);
        await fixture.Context.SaveChangesAsync();

        var shippedResult = Assert.IsType<OkObjectResult>(
            await controller.GetMyOrder(fixture.SalesOrder.Id, CancellationToken.None));
        var shippedOrder = Assert.IsType<SalesOrderDto>(shippedResult.Value);

        Assert.Equal("Done", shippedOrder.DeliveryState);
        Assert.NotNull(shippedOrder.Shipment);
        Assert.Equal(shipment.ShipmentNo, shippedOrder.Shipment.ShipmentNo);
        Assert.Equal(shipment.Carrier, shippedOrder.Shipment.Carrier);
        Assert.Equal(shipment.TrackingNo, shippedOrder.Shipment.TrackingNo);
        Assert.Equal(shippedAt, shippedOrder.Shipment.ShippedAt);
        Assert.Null(shippedOrder.Shipment.DeliveredAt);
        Assert.DoesNotContain(
            "ShippedByUserId",
            JsonSerializer.Serialize(shippedOrder),
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Customer_cannot_read_another_customers_order_or_shipment()
    {
        await using var fixture = await Fixture.CreateAsync();
        fixture.SalesOrder.CustomerUserId = fixture.OtherCustomerId;
        fixture.SalesOrder.FulfillmentTask!.Status = FulfillmentStatus.Done;
        fixture.Context.Shipments.Add(new Shipment
        {
            ShipmentNo = "SHP-PH6-OTHER",
            FulfillmentTaskId = fixture.SalesOrder.FulfillmentTask.Id,
            Carrier = "Carrier B",
            TrackingNo = "TRACK-OTHER",
            ShippedAt = DateTime.UtcNow,
            ShippedByUserId = fixture.Accountant.Id
        });
        await fixture.Context.SaveChangesAsync();

        var controller = fixture.CreateCustomerSalesOrderController();
        var result = await controller.GetMyOrder(
            fixture.SalesOrder.Id,
            CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task Sales_order_pages_are_stable_and_customer_pages_exclude_foreign_and_draft_orders()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.AddSalesOrderAsync(
            "phase6-customer",
            SalesOrderStatus.Confirmed);
        await fixture.AddSalesOrderAsync(
            "phase6-customer",
            SalesOrderStatus.Draft);
        await fixture.AddSalesOrderAsync(
            fixture.OtherCustomerId,
            SalesOrderStatus.Confirmed);
        var controller = fixture.CreateCustomerSalesOrderController();

        var firstPage = await GetMyOrdersPageAsync(controller, 1, 1);
        var secondPage = await GetMyOrdersPageAsync(controller, 2, 1);
        var allCustomerOrders = firstPage.Items
            .Concat(secondPage.Items)
            .ToList();

        Assert.Equal(2, firstPage.TotalCount);
        Assert.Equal(firstPage.TotalCount, secondPage.TotalCount);
        Assert.Single(firstPage.Items);
        Assert.Single(secondPage.Items);
        Assert.NotEqual(firstPage.Items[0].Id, secondPage.Items[0].Id);
        Assert.All(
            allCustomerOrders,
            order => Assert.Equal("phase6-customer", order.CustomerUserId));
        Assert.DoesNotContain(
            allCustomerOrders,
            order => order.Status == SalesOrderStatus.Draft.ToString());
    }

    [Fact]
    public async Task Sales_order_status_filter_is_applied_before_paging()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.AddSalesOrderAsync(
            "phase6-customer",
            SalesOrderStatus.Sent);
        await fixture.AddSalesOrderAsync(
            "phase6-customer",
            SalesOrderStatus.Sent);
        await fixture.AddSalesOrderAsync(
            fixture.OtherCustomerId,
            SalesOrderStatus.Sent);
        var service = fixture.CreateSalesOrderService();

        var page = await service.GetAllAsync(
            "phase6-customer",
            SalesOrderStatus.Sent,
            pageQuery: new PageQuery { Page = 1, PageSize = 1 });

        Assert.Single(page.Items);
        Assert.Equal(2, page.TotalCount);
        Assert.Equal(SalesOrderStatus.Sent.ToString(), page.Items[0].Status);
    }

    [Fact]
    public async Task Pagination_clamps_page_and_page_size_to_supported_bounds()
    {
        await using var fixture = await Fixture.CreateAsync();
        var service = fixture.CreateSalesOrderService();

        var result = await service.GetAllAsync(
            customerUserId: null,
            status: null,
            pageQuery: new PageQuery { Page = 0, PageSize = 101 });

        Assert.Equal(1, result.Page);
        Assert.Equal(100, result.PageSize);
        Assert.Equal(result.TotalCount, result.Items.Count);

        var negativePage = await service.GetAllAsync(
            customerUserId: null,
            status: null,
            pageQuery: new PageQuery { Page = -5, PageSize = -1 });

        Assert.Equal(1, negativePage.Page);
        Assert.Equal(1, negativePage.PageSize);
    }

    [Theory]
    [InlineData(UserRole.Customer)]
    [InlineData(UserRole.Sales)]
    [InlineData(UserRole.Warehouse)]
    public async Task Non_accountant_roles_are_forbidden_from_deleting_invoices(
        string role)
    {
        using var services = new ServiceCollection()
            .AddLogging()
            .AddAuthorization()
            .BuildServiceProvider();
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "caller"),
                new Claim(ClaimTypes.Role, role)
            ],
            "Test")),
            RequestServices = services
        };
        var authorizeAttribute = typeof(InvoiceController)
            .GetMethod(nameof(InvoiceController.Delete))!
            .GetCustomAttribute<AuthorizeAttribute>()!;
        var policy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireRole(authorizeAttribute.Roles!.Split(','))
            .Build();
        var evaluator = new PolicyEvaluator(
            services.GetRequiredService<IAuthorizationService>());
        var authenticationResult = await evaluator.AuthenticateAsync(
            policy,
            httpContext);

        var authorizationResult = await evaluator.AuthorizeAsync(
            policy,
            authenticationResult,
            httpContext,
            resource: null);

        Assert.True(authorizationResult.Forbidden);
    }

    private sealed class Fixture(
        SqliteConnection connection,
        ErpDbContext context) : IAsyncDisposable
    {
        public ErpDbContext Context { get; } = context;
        public UnitOfWork UnitOfWork { get; } = new(context);
        public AppUser Accountant { get; private set; } = null!;
        public string OtherCustomerId { get; private set; } = string.Empty;
        public int WarehouseId { get; private set; }
        public SalesOrder SalesOrder { get; private set; } = null!;
        public InvoiceService InvoiceService { get; private set; } = null!;

        public static async Task<Fixture> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();

            var options = new DbContextOptionsBuilder<ErpDbContext>()
                .UseSqlite(connection)
                .Options;
            var context = new ErpDbContext(options);
            await context.Database.EnsureCreatedAsync();

            var accountant = new AppUser
            {
                Id = "phase6-accountant",
                UserName = "phase6-accountant",
                Name = "Accountant"
            };
            var customer = new AppUser
            {
                Id = "phase6-customer",
                UserName = "phase6-customer",
                Name = "Customer"
            };
            var otherCustomer = new AppUser
            {
                Id = "phase6-other-customer",
                UserName = "phase6-other-customer",
                Name = "Other customer"
            };
            var category = new Category { Name = "Test category" };
            var warehouse = new Warehouse { Name = "Test warehouse" };
            context.Users.AddRange(accountant, customer, otherCustomer);
            context.Categories.Add(category);
            context.Warehouses.Add(warehouse);
            await context.SaveChangesAsync();

            var product = new Product
            {
                Code = "PH6-PRODUCT",
                Name = "Phase 6 product",
                CategoryId = category.Id,
                SalesPrice = 10m,
                CostPrice = 5m,
                ImageUrl = string.Empty,
                IsActive = true
            };
            var address = new CustomerAddress
            {
                CustomerUserId = customer.Id,
                Line1 = "Main Street",
                City = "Cairo"
            };
            context.Products.Add(product);
            context.CustomerAddresses.Add(address);
            await context.SaveChangesAsync();

            var salesOrder = new SalesOrder
            {
                OrderNo = $"SO-PH6-{Guid.NewGuid():N}"[..20],
                CustomerUserId = customer.Id,
                CreatedByUserId = accountant.Id,
                ShippingAddressId = address.Id,
                CreatedAt = DateTime.UtcNow,
                ValidUntil = DateTime.UtcNow.AddDays(2),
                Status = SalesOrderStatus.Confirmed
            };
            salesOrder.Lines.Add(new SalesOrderLine
            {
                ProductId = product.Id,
                Qty = 2m,
                UnitPrice = product.SalesPrice
            });
            var task = new FulfillmentTask
            {
                SalesOrder = salesOrder,
                WarehouseId = warehouse.Id,
                Status = FulfillmentStatus.Done,
                CreatedAt = DateTime.UtcNow
            };
            context.SalesOrders.Add(salesOrder);
            context.FulfillmentTasks.Add(task);
            await context.SaveChangesAsync();

            var fixture = new Fixture(connection, context)
            {
                Accountant = accountant,
                OtherCustomerId = otherCustomer.Id,
                WarehouseId = warehouse.Id,
                SalesOrder = salesOrder
            };
            fixture.InvoiceService = new InvoiceService(
                fixture.UnitOfWork,
                Options.Create(new InvoiceOptions { PaymentTermDays = 30 }));

            return fixture;
        }

        public SalesOrderController CreateCustomerSalesOrderController()
        {
            var controller = new SalesOrderController(CreateSalesOrderService())
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(new ClaimsIdentity(
                        [
                            new Claim(
                                ClaimTypes.NameIdentifier,
                                "phase6-customer"),
                            new Claim(ClaimTypes.Role, UserRole.Customer)
                        ],
                        "Test"))
                    }
                }
            };

            return controller;
        }

        public SalesOrderService CreateSalesOrderService()
        {
            return new SalesOrderService(
                UnitOfWork,
                documentNumberGenerator: null!,
                emailSender: null!,
                logger: NullLogger<SalesOrderService>.Instance);
        }

        public async Task AddSalesOrderAsync(
            string customerUserId,
            SalesOrderStatus status)
        {
            var address = new CustomerAddress
            {
                CustomerUserId = customerUserId,
                Line1 = "Additional Street",
                City = "Cairo"
            };
            Context.CustomerAddresses.Add(address);
            await Context.SaveChangesAsync();

            var productId = await Context.Products
                .Select(product => product.Id)
                .FirstAsync();
            var order = new SalesOrder
            {
                OrderNo = $"SO-PH6-{Guid.NewGuid():N}"[..20],
                CustomerUserId = customerUserId,
                CreatedByUserId = Accountant.Id,
                ShippingAddressId = address.Id,
                CreatedAt = DateTime.UtcNow,
                ValidUntil = DateTime.UtcNow.AddDays(2),
                Status = status
            };
            order.Lines.Add(new SalesOrderLine
            {
                ProductId = productId,
                Qty = 1m,
                UnitPrice = 10m
            });
            Context.SalesOrders.Add(order);
            Context.FulfillmentTasks.Add(new FulfillmentTask
            {
                SalesOrder = order,
                WarehouseId = WarehouseId,
                Status = FulfillmentStatus.Waiting,
                CreatedAt = DateTime.UtcNow
            });

            await Context.SaveChangesAsync();
        }

        public async Task<ERP.Domain.Entities.Invoice> CreateInvoiceAsync()
        {
            var result = await InvoiceService.CreateAsync(
                new CreateInvoiceDto { SalesOrderId = SalesOrder.Id },
                Accountant.Id);
            Assert.True(result.Succeeded);

            return await Context.Invoices.SingleAsync(
                invoice => invoice.Id == result.Value!.Id);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    private static async Task<PagedResult<SalesOrderDto>> GetMyOrdersPageAsync(
        SalesOrderController controller,
        int page,
        int pageSize)
    {
        var result = Assert.IsType<OkObjectResult>(await controller.GetMyOrders(
            new PageQuery { Page = page, PageSize = pageSize },
            CancellationToken.None));

        return Assert.IsType<PagedResult<SalesOrderDto>>(result.Value);
    }
}
