using ERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations;

public class BomLineConfiguration : IEntityTypeConfiguration<BomLine>
{
    public void Configure(EntityTypeBuilder<BomLine> builder)
    {
        builder.ToTable("BomLines");
        builder.HasKey(line => new { line.ProductId, line.RawMaterialId });
        builder.Property(line => line.QtyPerUnit)
            .HasPrecision(18, 3);

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(line => line.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(line => line.RawMaterial)
            .WithMany()
            .HasForeignKey(line => line.RawMaterialId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
