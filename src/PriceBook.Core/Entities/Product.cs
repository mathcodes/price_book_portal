namespace PriceBook.Core.Entities;

/// <summary>An item we buy from a vendor, with its current approved cost.</summary>
public class Product
{
    public int Id { get; set; }

    public int VendorId { get; set; }
    public Vendor? Vendor { get; set; }

    /// <summary>Vendor's SKU. Unique per vendor.</summary>
    public required string Sku { get; set; }

    public required string Description { get; set; }

    /// <summary>Unit of measure, e.g. "EA", "BX", "FT".</summary>
    public required string UnitOfMeasure { get; set; }

    public decimal CurrentCost { get; set; }

    public DateTime? CostUpdatedUtc { get; set; }

    public byte[] RowVersion { get; set; } = [];
}
