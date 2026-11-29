using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PriceBook.Infrastructure.Identity;

namespace PriceBook.Infrastructure.Persistence.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> b)
    {
        b.Property(u => u.DisplayName).HasMaxLength(100);

        b.HasOne(u => u.Vendor)
         .WithMany()
         .HasForeignKey(u => u.VendorId)
         .OnDelete(DeleteBehavior.SetNull);
    }
}
