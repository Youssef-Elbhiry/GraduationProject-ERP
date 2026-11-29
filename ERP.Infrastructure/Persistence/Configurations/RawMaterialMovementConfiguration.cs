using ERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations;

public class RawMaterialMovementConfiguration
    : IEntityTypeConfiguration<RawMaterialMovement>
{
    public void Configure(EntityTypeBuilder<RawMaterialMovement> builder)
    {
        builder.ToTable("RawMaterialMovements");
        builder.HasKey(movement => movement.Id);

        builder.Property(movement => movement.Type)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(movement => movement.QtyChange)
            .HasPrecision(18, 3);
        builder.Property(movement => movement.UserId)
            .HasMaxLength(450)
            .IsRequired();
        builder.Property(movement => movement.Note)
            .HasMaxLength(500);

        builder.HasOne(movement => movement.RawMaterial)
            .WithMany()
            .HasForeignKey(movement => movement.RawMaterialId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(movement => movement.Factory)
            .WithMany()
            .HasForeignKey(movement => movement.FactoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(movement => movement.User)
            .WithMany()
            .HasForeignKey(movement => movement.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(movement => movement.ProductionOrder)
            .WithMany()
            .HasForeignKey(movement => movement.ProductionOrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
