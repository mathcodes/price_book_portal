using System.Globalization;
using PriceBook.Core.Entities;

namespace PriceBook.Web.Services;

public static class CsvPriceSheetValidator
{
    private const decimal MaximumCost = 99999999999999.9999m;

    public static IReadOnlyList<PriceSheetLine> CreateLines(
        IEnumerable<CsvPriceSheetRow> rows,
        IEnumerable<Product> vendorProducts)
    {
        var productsBySku = vendorProducts.ToDictionary(product => product.Sku, StringComparer.OrdinalIgnoreCase);
        var seenSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lines = new List<PriceSheetLine>();

        foreach (var row in rows)
        {
            var sku = row.Sku.Trim();
            var description = row.Description.Trim();
            var unitOfMeasure = row.UnitOfMeasure.Trim();
            var errors = new List<string>();
            if (row.Error is not null)
                errors.Add(row.Error);
            if (sku.Length == 0)
                errors.Add("SKU is required.");
            else if (sku.Length > 50)
                errors.Add("SKU must be 50 characters or fewer.");
            if (!seenSkus.Add(sku))
                errors.Add("SKU appears more than once in this file.");
            if (unitOfMeasure.Length == 0)
                errors.Add("Unit of measure is required.");
            else if (unitOfMeasure.Length > 10)
                errors.Add("Unit of measure must be 10 characters or fewer.");
            if (description.Length > 400)
                errors.Add("Description must be 400 characters or fewer.");

            var hasValidCost = decimal.TryParse(
                row.NewCost.Trim(),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var newCost);
            if (!hasValidCost)
                errors.Add("Cost must be a number using a period as the decimal separator.");
            else if (newCost <= 0m || newCost > MaximumCost)
                errors.Add("Cost must be greater than zero and fit the supported price precision.");
            else if (decimal.Round(newCost, 4) != newCost)
                errors.Add("Cost may have no more than four decimal places.");

            productsBySku.TryGetValue(sku, out var product);
            if (product is null && description.Length == 0)
                errors.Add("Description is required for a new SKU.");
            if (product is not null &&
                unitOfMeasure.Length > 0 &&
                !string.Equals(product.UnitOfMeasure, unitOfMeasure, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"Unit of measure must match the current product value ({product.UnitOfMeasure}).");
            }

            lines.Add(new PriceSheetLine
            {
                LineNumber = row.LineNumber,
                Sku = sku,
                Description = description.Length > 0 ? description : product?.Description,
                UnitOfMeasure = unitOfMeasure,
                NewCost = hasValidCost ? newCost : 0m,
                PreviousCost = product?.CurrentCost,
                ProductId = product?.Id,
                ValidationError = errors.Count == 0
                    ? null
                    : string.Join(" ", errors).Length > 500
                        ? string.Join(" ", errors)[..500]
                        : string.Join(" ", errors)
            });
        }

        return lines;
    }
}
