using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PriceBook.Core.Entities;

namespace PriceBook.Infrastructure.Persistence.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.Property(p => p.Sku).HasMaxLength(50);
        b.Property(p => p.Description).HasMaxLength(400);
        b.Property(p => p.UnitOfMeasure).HasMaxLength(10);
        b.Property(p => p.RowVersion).IsRowVersion();

        b.HasIndex(p => new { p.VendorId, p.Sku }).IsUnique();

        b.HasOne(p => p.Vendor)
         .WithMany(v => v.Products)
         .HasForeignKey(p => p.VendorId)
         .OnDelete(DeleteBehavior.Restrict);
    }
}
