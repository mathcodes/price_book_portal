using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PriceBook.Core.Entities;

namespace PriceBook.Infrastructure.Persistence.Configurations;

public class VendorConfiguration : IEntityTypeConfiguration<Vendor>
{
    public void Configure(EntityTypeBuilder<Vendor> b)
    {
        b.Property(v => v.Code).HasMaxLength(20);
        b.Property(v => v.Name).HasMaxLength(200);
        b.HasIndex(v => v.Code).IsUnique();
        b.Property(v => v.CreatedUtc).HasDefaultValueSql("SYSUTCDATETIME()");
    }
}
