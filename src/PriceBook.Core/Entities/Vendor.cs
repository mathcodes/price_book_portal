namespace PriceBook.Core.Entities;

/// <summary>A supplier that publishes costs for the products it sells to us.</summary>
public class Vendor
{
    public int Id { get; set; }

    /// <summary>Short business key, e.g. "ACME01". Unique.</summary>
    public required string Code { get; set; }

    public required string Name { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedUtc { get; set; }

    public ICollection<Product> Products { get; } = [];

    public ICollection<PriceSheet> PriceSheets { get; } = [];
}
