using ERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(payment => payment.Id);

        builder.Property(payment => payment.Method)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(payment => payment.Amount)
            .HasColumnType("decimal(18,2)")
            .IsRequired();
        builder.Property(payment => payment.Reference)
            .HasMaxLength(200);
        builder.Property(payment => payment.RecordedByUserId)
            .HasMaxLength(450)
            .IsRequired();
        builder.HasIndex(payment => payment.InvoiceId);

        builder.HasOne(payment => payment.Invoice)
            .WithMany(invoice => invoice.Payments)
            .HasForeignKey(payment => payment.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(payment => payment.RecordedByUser)
            .WithMany()
            .HasForeignKey(payment => payment.RecordedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
