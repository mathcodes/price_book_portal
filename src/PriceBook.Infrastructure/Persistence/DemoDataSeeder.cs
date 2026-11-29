using Microsoft.EntityFrameworkCore;
using PriceBook.Core.Entities;

namespace PriceBook.Infrastructure.Persistence;

/// <summary>Adds a few vendors and products so the app has something to show. Runs only on an empty database.</summary>
public static class DemoDataSeeder
{
    public static async Task SeedAsync(PriceBookDbContext db, CancellationToken ct = default)
    {
        if (await db.Vendors.AnyAsync(ct))
            return;

        var acme = new Vendor { Code = "ACME01", Name = "Acme Industrial Supply" };
        acme.Products.Add(new Product { Sku = "AC-1001", Description = "Hex Bolt 1/2-13 x 2\" Grade 5", UnitOfMeasure = "BX", CurrentCost = 18.4500m });
        acme.Products.Add(new Product { Sku = "AC-1002", Description = "Flat Washer 1/2\" Zinc", UnitOfMeasure = "BX", CurrentCost = 6.2000m });
        acme.Products.Add(new Product { Sku = "AC-2040", Description = "Safety Glasses, Clear Anti-Fog", UnitOfMeasure = "EA", CurrentCost = 3.1750m });

        var tarheel = new Vendor { Code = "THW02", Name = "Tar Heel Wire & Cable" };
        tarheel.Products.Add(new Product { Sku = "TH-12-2", Description = "12/2 NM-B Romex w/ Ground, 250 ft", UnitOfMeasure = "RL", CurrentCost = 112.9000m });
        tarheel.Products.Add(new Product { Sku = "TH-THHN-10", Description = "THHN 10 AWG Stranded, Black", UnitOfMeasure = "FT", CurrentCost = 0.3825m });

        db.Vendors.AddRange(acme, tarheel);
        await db.SaveChangesAsync(ct);
    }
}
