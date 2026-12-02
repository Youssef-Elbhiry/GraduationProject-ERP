using ERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations;

public class RawMaterialStockConfiguration : IEntityTypeConfiguration<RawMaterialStock>
{
    public void Configure(EntityTypeBuilder<RawMaterialStock> builder)
    {
        builder.ToTable("RawMaterialStocks");
        builder.HasKey(stock => new { stock.RawMaterialId, stock.FactoryId });
        builder.Property(stock => stock.OnHandQty)
            .HasPrecision(18, 3);
        builder.Property(stock => stock.RowVersion)
            .IsRequired()
            .IsConcurrencyToken()
            .ValueGeneratedNever();

        builder.HasOne(stock => stock.RawMaterial)
            .WithMany()
            .HasForeignKey(stock => stock.RawMaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(stock => stock.Factory)
            .WithMany()
            .HasForeignKey(stock => stock.FactoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
