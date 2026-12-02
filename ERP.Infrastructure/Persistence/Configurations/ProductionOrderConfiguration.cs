using ERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations;

public class ProductionOrderConfiguration : IEntityTypeConfiguration<ProductionOrder>
{
    public void Configure(EntityTypeBuilder<ProductionOrder> builder)
    {
        builder.ToTable("ProductionOrders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Qty)
            .HasPrecision(18, 3);
        builder.Property(order => order.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne(order => order.Product)
            .WithMany()
            .HasForeignKey(order => order.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(order => order.Factory)
            .WithMany()
            .HasForeignKey(order => order.FactoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(order => order.FulfillmentTask)
            .WithMany()
            .HasForeignKey(order => order.FulfillmentTaskId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
