using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PriceBook.Core.Entities;

namespace PriceBook.Infrastructure.Persistence.Configurations;

public class PriceSheetLineConfiguration : IEntityTypeConfiguration<PriceSheetLine>
{
    public void Configure(EntityTypeBuilder<PriceSheetLine> b)
    {
        b.Property(l => l.Sku).HasMaxLength(50);
        b.Property(l => l.Description).HasMaxLength(400);
        b.Property(l => l.UnitOfMeasure).HasMaxLength(10);
        b.Property(l => l.ValidationError).HasMaxLength(500);

        b.HasIndex(l => new { l.PriceSheetId, l.LineNumber }).IsUnique();

        b.HasOne(l => l.Product)
         .WithMany()
         .HasForeignKey(l => l.ProductId)
         .OnDelete(DeleteBehavior.NoAction);

        b.Ignore(l => l.PercentChange);
    }
}
