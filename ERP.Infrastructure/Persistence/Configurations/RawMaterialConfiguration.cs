using ERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations;

public class RawMaterialConfiguration : IEntityTypeConfiguration<RawMaterial>
{
    public void Configure(EntityTypeBuilder<RawMaterial> builder)
    {
        builder.ToTable("RawMaterials");
        builder.HasKey(material => material.Id);

        builder.Property(material => material.Code)
            .HasMaxLength(50)
            .IsRequired();
        builder.HasIndex(material => material.Code)
            .IsUnique();
        builder.Property(material => material.Name)
            .HasMaxLength(150)
            .IsRequired();
        builder.Property(material => material.Unit)
            .HasMaxLength(30)
            .IsRequired();
    }
}
