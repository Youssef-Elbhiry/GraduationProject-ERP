using System.Reflection;
using System.Security.Claims;
using ERP.API.Controllers;
using ERP.Application.Invoice;
using ERP.Application.Invoice.Dtos;
using ERP.Domain.Constants;
using ERP.Domain.Entities;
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

public class Phase5Tests
{
    [Fact]
    public async Task Customer_cannot_read_another_customers_invoice_or_a_draft()
    {
        await using var fixture = await Fixture.CreateAsync();
        var foreignInvoice = await fixture.CreateInvoiceAsync("customer-b");
        var draftInvoice = await fixture.CreateInvoiceAsync("customer-a");
        await fixture.IssueAsync(foreignInvoice.Id);

        var service = fixture.CreateService();
        var controller = new InvoiceController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = CreateCustomerPrincipal()
                }
            }
        };

        Assert.IsType<NotFoundObjectResult>(await controller.GetMyInvoice(
            foreignInvoice.Id,
            CancellationToken.None));
        Assert.IsType<NotFoundObjectResult>(await controller.GetMyInvoice(
            draftInvoice.Id,
            CancellationToken.None));
    }

    [Fact]
    public async Task Customer_calling_staff_invoice_list_is_forbidden()
    {
        using var services = new ServiceCollection()
            .AddLogging()
            .AddAuthorization()
            .BuildServiceProvider();
        var httpContext = new DefaultHttpContext
        {
            User = CreateCustomerPrincipal(),
            RequestServices = services
        };
        var roles = typeof(InvoiceController)
            .GetMethod(nameof(InvoiceController.GetAll))!
            .GetCustomAttribute<AuthorizeAttribute>()!
            .Roles!;
        var policy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireRole(roles.Split(','))
            .Build();
        var evaluator = new PolicyEvaluator(
            services.GetRequiredService<IAuthorizationService>());
        var authentication = await evaluator.AuthenticateAsync(policy, httpContext);

        var result = await evaluator.AuthorizeAsync(
            policy,
            authentication,
            httpContext,
            resource: null);

        Assert.True(result.Forbidden);
    }

    [Fact]
    public async Task Invoice_requires_done_task_and_is_unique_per_order()
    {
        await using var fixture = await Fixture.CreateAsync();
        var order = await fixture.CreateSalesOrderAsync("customer-a");
        order.FulfillmentTask!.Status = FulfillmentStatus.Waiting;
        await fixture.Context.SaveChangesAsync();
        var service = fixture.CreateService();
        var createDto = new CreateInvoiceDto { SalesOrderId = order.Id };

        var beforeDone = await service.CreateAsync(createDto, fixture.Accountant.Id);
        Assert.Equal(409, beforeDone.StatusCode);

        order.FulfillmentTask!.Status = FulfillmentStatus.Done;
        await fixture.Context.SaveChangesAsync();

        var created = await service.CreateAsync(createDto, fixture.Accountant.Id);
        var duplicate = await service.CreateAsync(createDto, fixture.Accountant.Id);

        Assert.True(created.Succeeded);
        Assert.Equal("Draft", created.Value!.Status);
        Assert.Equal(409, duplicate.StatusCode);
    }

    [Fact]
    public async Task Draft_invoice_and_payment_above_balance_are_rejected()
    {
        await using var fixture = await Fixture.CreateAsync();
        var invoice = await fixture.CreateInvoiceAsync("customer-a");
        var service = fixture.CreateService();
        var paymentDto = new CreatePaymentDto
        {
            Method = PaymentMethod.Cash,
            Amount = 10m,
            PaidAt = DateTime.UtcNow
        };

        var draftPayment = await service.RecordPaymentAsync(
            invoice.Id,
            paymentDto,
            fixture.Accountant.Id);
        Assert.Equal(409, draftPayment.StatusCode);

        await fixture.IssueAsync(invoice.Id);
        paymentDto.Amount = 101m;

        var excessivePayment = await service.RecordPaymentAsync(
            invoice.Id,
            paymentDto,
            fixture.Accountant.Id);

        Assert.Equal(409, excessivePayment.StatusCode);
        Assert.Empty(await fixture.Context.Payments.ToListAsync());
    }

    [Fact]
    public async Task Payment_state_transitions_from_unpaid_to_partial_to_paid_and_overdue()
    {
        await using var fixture = await Fixture.CreateAsync();
        var invoice = await fixture.CreateInvoiceAsync("customer-a");
        var service = fixture.CreateService();
        await fixture.IssueAsync(invoice.Id);

        var unpaid = await service.GetByIdAsync(invoice.Id);
        Assert.Equal("Unpaid", unpaid!.PaymentState);

        await fixture.RecordPaymentAsync(invoice.Id, 40m);
        var partiallyPaid = await service.GetByIdAsync(invoice.Id);
        Assert.Equal("PartiallyPaid", partiallyPaid!.PaymentState);

        await fixture.RecordPaymentAsync(invoice.Id, 60m);
        var paid = await service.GetByIdAsync(invoice.Id);
        Assert.Equal("Paid", paid!.PaymentState);

        var overdueInvoice = await fixture.CreateInvoiceAsync("customer-b");
        await fixture.IssueAsync(overdueInvoice.Id);
        overdueInvoice.DueDate = DateTime.UtcNow.AddDays(-1);
        await fixture.Context.SaveChangesAsync();

        var overdue = await service.GetByIdAsync(overdueInvoice.Id);
        Assert.Equal("Overdue", overdue!.PaymentState);
    }

    [Fact]
    public async Task Product_price_changes_do_not_change_order_invoice_total()
    {
        await using var fixture = await Fixture.CreateAsync();
        var order = await fixture.CreateSalesOrderAsync("customer-a");
        fixture.Product.SalesPrice = 99m;
        order.FulfillmentTask!.Status = FulfillmentStatus.Done;
        await fixture.Context.SaveChangesAsync();

        var service = fixture.CreateService();
        var created = await service.CreateAsync(
            new CreateInvoiceDto { SalesOrderId = order.Id },
            fixture.Accountant.Id);

        Assert.True(created.Succeeded);
        Assert.Equal(100m, created.Value!.Total);
    }

    private static ClaimsPrincipal CreateCustomerPrincipal()
    {
        return new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "customer-a"),
            new Claim(ClaimTypes.Role, UserRole.Customer)
        ],
        "Test"));
    }

    private sealed class Fixture(
        SqliteConnection connection,
        ErpDbContext context) : IAsyncDisposable
    {
        public ErpDbContext Context { get; } = context;
        public UnitOfWork UnitOfWork { get; } = new(context);
        public AppUser Accountant { get; private set; } = null!;
        public Product Product { get; private set; } = null!;
        public int WarehouseId { get; private set; }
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

            var accountant = new AppUser
            {
                Id = "accountant-user",
                UserName = "accountant-user",
                Name = "Accountant"
            };
            var customerA = new AppUser
            {
                Id = "customer-a",
                UserName = "customer-a",
                Name = "Customer A"
            };
            var customerB = new AppUser
            {
                Id = "customer-b",
                UserName = "customer-b",
                Name = "Customer B"
            };
            var category = new Category { Name = "Test category" };
            var warehouse = new Warehouse { Name = "Test warehouse" };
            context.Users.AddRange(accountant, customerA, customerB);
            context.Categories.Add(category);
            context.Warehouses.Add(warehouse);
            await context.SaveChangesAsync();

            var product = new Product
            {
                Code = "PH5-PRODUCT",
                Name = "Invoice product",
                CategoryId = category.Id,
                SalesPrice = 50m,
                CostPrice = 25m,
                ImageUrl = string.Empty,
                IsActive = true
            };
            context.Products.Add(product);
            await context.SaveChangesAsync();

            return new Fixture(connection, context)
            {
                Accountant = accountant,
                Product = product,
                Category = category,
                WarehouseId = warehouse.Id
            };
        }

        public InvoiceService CreateService()
        {
            return new InvoiceService(
                UnitOfWork,
                Options.Create(new InvoiceOptions { PaymentTermDays = 30 }));
        }

        public async Task<SalesOrder> CreateSalesOrderAsync(string customerUserId)
        {
            var address = new CustomerAddress
            {
                CustomerUserId = customerUserId,
                Line1 = "Main Street",
                City = "Cairo"
            };
            Context.CustomerAddresses.Add(address);
            await Context.SaveChangesAsync();

            var order = new SalesOrder
            {
                OrderNo = $"SO-PH5-{Guid.NewGuid():N}"[..20],
                CustomerUserId = customerUserId,
                CreatedByUserId = Accountant.Id,
                ShippingAddressId = address.Id,
                CreatedAt = DateTime.UtcNow,
                ValidUntil = DateTime.UtcNow.AddDays(2),
                Status = SalesOrderStatus.Confirmed
            };
            order.Lines.Add(new SalesOrderLine
            {
                ProductId = Product.Id,
                Qty = 2m,
                UnitPrice = 50m
            });
            var task = new FulfillmentTask
            {
                SalesOrder = order,
                WarehouseId = WarehouseId,
                Status = FulfillmentStatus.Done,
                CreatedAt = DateTime.UtcNow
            };
            Context.SalesOrders.Add(order);
            Context.FulfillmentTasks.Add(task);
            await Context.SaveChangesAsync();

            return order;
        }

        public async Task<ERP.Domain.Entities.Invoice> CreateInvoiceAsync(
            string customerUserId)
        {
            var order = await CreateSalesOrderAsync(customerUserId);
            var service = CreateService();
            var result = await service.CreateAsync(
                new CreateInvoiceDto { SalesOrderId = order.Id },
                Accountant.Id);

            Assert.True(result.Succeeded);
            return await Context.Invoices.SingleAsync(invoice => invoice.Id == result.Value!.Id);
        }

        public async Task IssueAsync(int invoiceId)
        {
            var result = await CreateService().IssueAsync(invoiceId);
            Assert.True(result.Succeeded);
        }

        public async Task RecordPaymentAsync(
            int invoiceId,
            decimal amount,
            bool expectSuccess = true)
        {
            var result = await CreateService().RecordPaymentAsync(
                invoiceId,
                new CreatePaymentDto
                {
                    Method = PaymentMethod.BankTransfer,
                    Amount = amount,
                    PaidAt = DateTime.UtcNow
                },
                Accountant.Id);

            Assert.Equal(expectSuccess, result.Succeeded);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
