using PriceBook.Core.Entities;

namespace PriceBook.Tests.Domain;

public class PriceSheetTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 14, 0, 0, DateTimeKind.Utc);

    private static PriceSheet NewSheet(params PriceSheetLine[] lines)
    {
        var sheet = new PriceSheet
        {
            VendorId = 1,
            OriginalFileName = "acme-jan.csv",
            EffectiveDate = new DateOnly(2027, 1, 1),
            UploadedByUserId = "vendor-user",
            UploadedUtc = Now
        };
        foreach (var line in lines) sheet.Lines.Add(line);
        return sheet;
    }

    private static PriceSheetLine Line(decimal newCost, decimal? previousCost = null, string? error = null) => new()
    {
        LineNumber = 1,
        Sku = "AC-1001",
        UnitOfMeasure = "BX",
        NewCost = newCost,
        PreviousCost = previousCost,
        ValidationError = error
    };

    [Fact]
    public void New_sheet_starts_as_draft()
    {
        Assert.Equal(PriceSheetStatus.Draft, NewSheet().Status);
    }

    [Fact]
    public void Submit_with_valid_lines_moves_to_submitted()
    {
        var sheet = NewSheet(Line(10m));

        sheet.Submit(Now);

        Assert.Equal(PriceSheetStatus.Submitted, sheet.Status);
        Assert.Equal(Now, sheet.SubmittedUtc);
    }

    [Fact]
    public void Submit_without_lines_throws()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => NewSheet().Submit(Now));
        Assert.Contains("at least one line", ex.Message);
    }

    [Fact]
    public void Submit_with_validation_errors_throws()
    {
        var sheet = NewSheet(Line(10m, error: "Cost must be greater than zero."));

        Assert.Throws<InvalidOperationException>(() => sheet.Submit(Now));
        Assert.Equal(PriceSheetStatus.Draft, sheet.Status);
    }

    [Fact]
    public void Approve_records_reviewer_and_time()
    {
        var sheet = NewSheet(Line(10m));
        sheet.Submit(Now);

        sheet.Approve("buyer-user", Now.AddHours(2), "Looks good");

        Assert.Equal(PriceSheetStatus.Approved, sheet.Status);
        Assert.Equal("buyer-user", sheet.ReviewedByUserId);
        Assert.Equal(Now.AddHours(2), sheet.ReviewedUtc);
        Assert.Equal("Looks good", sheet.ReviewNotes);
    }

    [Fact]
    public void Approve_a_draft_throws()
    {
        var sheet = NewSheet(Line(10m));

        Assert.Throws<InvalidOperationException>(() => sheet.Approve("buyer-user", Now));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Reject_requires_a_reason(string? notes)
    {
        var sheet = NewSheet(Line(10m));
        sheet.Submit(Now);

        Assert.Throws<InvalidOperationException>(() => sheet.Reject("buyer-user", Now, notes!));
        Assert.Equal(PriceSheetStatus.Submitted, sheet.Status);
    }

    [Fact]
    public void Cannot_approve_after_rejecting()
    {
        var sheet = NewSheet(Line(10m));
        sheet.Submit(Now);
        sheet.Reject("buyer-user", Now, "Costs up 40% with no notice");

        Assert.Throws<InvalidOperationException>(() => sheet.Approve("buyer-user", Now));
    }

    [Theory]
    [InlineData(10.00, 11.00, 0.10)]
    [InlineData(20.00, 15.00, -0.25)]
    [InlineData(3.1750, 3.1750, 0.00)]
    public void PercentChange_is_relative_to_previous_cost(decimal previous, decimal next, decimal expected)
    {
        Assert.Equal(expected, Line(next, previous).PercentChange);
    }

    [Fact]
    public void PercentChange_is_null_for_new_skus()
    {
        Assert.Null(Line(10m, previousCost: null).PercentChange);
    }
}
