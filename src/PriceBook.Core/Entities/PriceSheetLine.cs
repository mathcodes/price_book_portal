namespace PriceBook.Core.Entities;

/// <summary>One row from an uploaded price sheet.</summary>
public class PriceSheetLine
{
    public int Id { get; set; }

    public int PriceSheetId { get; set; }
    public PriceSheet? PriceSheet { get; set; }

    /// <summary>Row number in the original file, so errors can point back to it.</summary>
    public int LineNumber { get; set; }

    public required string Sku { get; set; }

    public string? Description { get; set; }

    public required string UnitOfMeasure { get; set; }

    public decimal NewCost { get; set; }

    /// <summary>Cost on file when the sheet was uploaded; null for a new SKU.</summary>
    public decimal? PreviousCost { get; set; }

    /// <summary>Matched product, if the SKU already exists for this vendor.</summary>
    public int? ProductId { get; set; }
    public Product? Product { get; set; }

    /// <summary>Set when the row failed validation; a sheet with errors cannot be submitted.</summary>
    public string? ValidationError { get; set; }

    /// <summary>Change versus the previous cost, as a fraction (0.05 = +5%). Null for new SKUs.</summary>
    public decimal? PercentChange =>
        PreviousCost is > 0m ? Math.Round((NewCost - PreviousCost.Value) / PreviousCost.Value, 4) : null;
}
