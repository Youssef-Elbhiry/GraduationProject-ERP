using ERP.Application.Auth;
using ERP.Application.Customer;
using ERP.Application.Warehouse;
using ERP.Application.Factory;
using ERP.Application.SalesOrder;
using ERP.Application.ProductStock;
using ERP.Application.RawMaterial;
using ERP.Application.Bom;
using ERP.Application.RawMaterialStock;
using ERP.Application.ProductionOrder;
using ERP.Application.Invoice;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Application.Extensions;

  public static class ServiceCollectionExtension
{
    public static void AddApplication(this IServiceCollection services, IConfiguration configuration)
    {

        var assembly = typeof(ServiceCollectionExtension).Assembly;
        services.AddAutoMapper(assembly);

        //services.AddValidatorsFromAssembly(assembly);

        //services.AddFluentValidationAutoValidation();
        //services.AddFluentValidationClientsideAdapters();

        services.AddScoped<IAuthService , AuthService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IWarehouseService, WarehouseService>();
        services.AddScoped<IFactoryService, FactoryService>();
        services.AddScoped<ISalesOrderService, SalesOrderService>();
        services.AddScoped<IProductStockService, ProductStockService>();
        services.AddScoped<ShipmentService>();
        services.AddScoped<IRawMaterialService, RawMaterialService>();
        services.AddScoped<IBomService, BomService>();
        services.AddScoped<IRawMaterialStockService, RawMaterialStockService>();
        services.AddScoped<IProductionOrderService, ProductionOrderService>();
        services.AddScoped<IInvoiceService, InvoiceService>();

        services.Configure<JwtOptions>(configuration.GetSection("JWT"));
        services.Configure<InvoiceOptions>(configuration.GetSection("Invoice"));
    }
}
