using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PriceBook.Core.Entities;
using PriceBook.Infrastructure.Identity;

namespace PriceBook.Infrastructure.Persistence;

public class PriceBookDbContext(DbContextOptions<PriceBookDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<PriceSheet> PriceSheets => Set<PriceSheet>();
    public DbSet<PriceSheetLine> PriceSheetLines => Set<PriceSheetLine>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity tables first
        builder.ApplyConfigurationsFromAssembly(typeof(PriceBookDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Money everywhere: 18 digits, 4 decimal places (distribution costs often go to 4 places).
        configurationBuilder.Properties<decimal>().HavePrecision(18, 4);
    }
}
