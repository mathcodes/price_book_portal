using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PriceBook.Core.Entities;

namespace PriceBook.Infrastructure.Persistence.Configurations;

public class PriceSheetConfiguration : IEntityTypeConfiguration<PriceSheet>
{
    public void Configure(EntityTypeBuilder<PriceSheet> b)
    {
        b.Property(s => s.OriginalFileName).HasMaxLength(260);
        b.Property(s => s.UploadedByUserId).HasMaxLength(450);
        b.Property(s => s.ReviewedByUserId).HasMaxLength(450);
        b.Property(s => s.ReviewNotes).HasMaxLength(2000);

        // Store the enum as readable text ("Submitted") rather than an int.
        b.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);

        b.Property(s => s.RowVersion).IsRowVersion();

        b.HasIndex(s => new { s.Status, s.UploadedUtc });

        b.HasOne(s => s.Vendor)
         .WithMany(v => v.PriceSheets)
         .HasForeignKey(s => s.VendorId)
         .OnDelete(DeleteBehavior.Restrict);

        b.HasMany(s => s.Lines)
         .WithOne(l => l.PriceSheet)
         .HasForeignKey(l => l.PriceSheetId)
         .OnDelete(DeleteBehavior.Cascade);

        b.Ignore(s => s.HasErrors);
    }
}
