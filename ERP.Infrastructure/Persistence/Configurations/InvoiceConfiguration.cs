using ERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations;

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");
        builder.HasKey(invoice => invoice.Id);

        builder.Property(invoice => invoice.InvoiceNo)
            .HasMaxLength(40);
        builder.HasIndex(invoice => invoice.InvoiceNo)
            .IsUnique()
            .HasFilter("[InvoiceNo] IS NOT NULL");
        builder.HasIndex(invoice => invoice.SalesOrderId)
            .IsUnique();
        builder.Property(invoice => invoice.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(invoice => invoice.CreatedByUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.HasOne(invoice => invoice.SalesOrder)
            .WithOne()
            .HasForeignKey<Invoice>(invoice => invoice.SalesOrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(invoice => invoice.CreatedByUser)
            .WithMany()
            .HasForeignKey(invoice => invoice.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
