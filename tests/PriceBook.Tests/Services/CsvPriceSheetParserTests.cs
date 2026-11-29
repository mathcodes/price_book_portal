using System.Text;
using PriceBook.Core.Entities;
using PriceBook.Web.Services;

namespace PriceBook.Tests.Services;

public class CsvPriceSheetParserTests
{
    private readonly CsvPriceSheetParser _parser = new();

    [Fact]
    public void Parse_accepts_reordered_headers_and_quoted_commas()
    {
        using var input = Csv("""
            NewCost,UnitOfMeasure,Sku,Description
            12.3400,EA,ABC-1,"Widget, large"
            """);

        var rows = _parser.Parse(input);

        var row = Assert.Single(rows);
        Assert.Equal(2, row.LineNumber);
        Assert.Equal("ABC-1", row.Sku);
        Assert.Equal("Widget, large", row.Description);
        Assert.Equal("12.3400", row.NewCost);
    }

    [Fact]
    public void Parse_rejects_files_missing_required_columns()
    {
        using var input = Csv("Sku,NewCost\nABC-1,12.00");

        var exception = Assert.Throws<CsvImportException>(() => _parser.Parse(input));

        Assert.Contains("Description", exception.Message);
        Assert.Contains("UnitOfMeasure", exception.Message);
    }

    [Fact]
    public void Parse_keeps_column_count_errors_on_the_affected_row()
    {
        using var input = Csv("""
            Sku,Description,UnitOfMeasure,NewCost
            ABC-1,Widget,EA,12.00,unexpected
            """);

        var row = Assert.Single(_parser.Parse(input));

        Assert.Contains("Expected 4 columns", row.Error);
    }

    [Fact]
    public void Validator_matches_existing_products_and_rejects_duplicate_or_invalid_rows()
    {
        var product = new Product
        {
            Id = 7,
            VendorId = 3,
            Sku = "ABC-1",
            Description = "Current widget",
            UnitOfMeasure = "EA",
            CurrentCost = 10m
        };
        var rows = new[]
        {
            new CsvPriceSheetRow(2, "abc-1", "Updated widget", "EA", "12.5"),
            new CsvPriceSheetRow(3, "ABC-1", "Duplicate", "EA", "not-a-price"),
            new CsvPriceSheetRow(4, "NEW-1", "", "EA", "4.12345")
        };

        var lines = CsvPriceSheetValidator.CreateLines(rows, [product]);

        Assert.Equal(3, lines.Count);
        Assert.Equal(7, lines[0].ProductId);
        Assert.Equal(10m, lines[0].PreviousCost);
        Assert.Null(lines[0].ValidationError);
        Assert.Contains("more than once", lines[1].ValidationError);
        Assert.Contains("number", lines[1].ValidationError);
        Assert.Contains("Description is required", lines[2].ValidationError);
        Assert.Contains("four decimal places", lines[2].ValidationError);
    }

    private static MemoryStream Csv(string contents) =>
        new(Encoding.UTF8.GetBytes(contents));
}
