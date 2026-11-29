using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PriceBook.Core.Entities;
using PriceBook.Core.Security;
using PriceBook.Infrastructure.Identity;
using PriceBook.Infrastructure.Persistence;
using PriceBook.Web.Models;
using PriceBook.Web.Services;

namespace PriceBook.Web.Controllers;

[Authorize(Roles = Roles.Vendor)]
public class VendorPriceSheetsController(
    PriceBookDbContext db,
    UserManager<ApplicationUser> userManager,
    CsvPriceSheetParser parser) : Controller
{
    private const long MaximumUploadBytes = 5 * 1024 * 1024;

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var vendorId = await GetVendorIdAsync();
        if (vendorId is null)
            return Forbid();

        var sheets = await db.PriceSheets
            .Where(sheet => sheet.VendorId == vendorId)
            .OrderByDescending(sheet => sheet.UploadedUtc)
            .ToListAsync(cancellationToken);

        return View(sheets);
    }

    [HttpGet]
    public IActionResult Create() => View(new PriceSheetUploadModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaximumUploadBytes)]
    public async Task<IActionResult> Create(PriceSheetUploadModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var file = model.File!;
        if (file.Length == 0)
            ModelState.AddModelError(nameof(model.File), "Choose a non-empty CSV file.");
        else if (file.Length > MaximumUploadBytes)
            ModelState.AddModelError(nameof(model.File), "The CSV file must be 5 MB or smaller.");
        else if (!string.Equals(Path.GetExtension(file.FileName), ".csv", StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(model.File), "Only CSV files are supported.");

        var fileName = Path.GetFileName(file.FileName);
        if (fileName.Length > 260)
            ModelState.AddModelError(nameof(model.File), "The file name must be 260 characters or fewer.");

        var vendorId = await GetVendorIdAsync();
        var vendorIsActive = vendorId is not null && await db.Vendors
            .AnyAsync(vendor => vendor.Id == vendorId && vendor.IsActive, cancellationToken);
        if (!vendorIsActive)
            return Forbid();

        if (!ModelState.IsValid)
            return View(model);

        IReadOnlyList<CsvPriceSheetRow> rows;
        try
        {
            await using var input = file.OpenReadStream();
            rows = parser.Parse(input);
        }
        catch (CsvImportException exception)
        {
            ModelState.AddModelError(nameof(model.File), exception.Message);
            return View(model);
        }

        var products = await db.Products
            .AsNoTracking()
            .Where(product => product.VendorId == vendorId)
            .ToListAsync(cancellationToken);
        var lines = CsvPriceSheetValidator.CreateLines(rows, products);
        var userId = userManager.GetUserId(User);
        if (userId is null)
            return Challenge();

        var sheet = new PriceSheet
        {
            VendorId = vendorId!.Value,
            OriginalFileName = fileName,
            EffectiveDate = model.EffectiveDate!.Value,
            UploadedByUserId = userId,
            UploadedUtc = DateTime.UtcNow
        };
        foreach (var line in lines)
            sheet.Lines.Add(line);

        db.PriceSheets.Add(sheet);
        await db.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(Details), new { id = sheet.Id });
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var vendorId = await GetVendorIdAsync();
        if (vendorId is null)
            return Forbid();

        var sheet = await db.PriceSheets
            .Include(priceSheet => priceSheet.Lines)
            .SingleOrDefaultAsync(
                priceSheet => priceSheet.Id == id && priceSheet.VendorId == vendorId,
                cancellationToken);
        return sheet is null ? NotFound() : View(sheet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(int id, CancellationToken cancellationToken)
    {
        var vendorId = await GetVendorIdAsync();
        if (vendorId is null)
            return Forbid();

        var sheet = await db.PriceSheets
            .Include(priceSheet => priceSheet.Lines)
            .SingleOrDefaultAsync(
                priceSheet => priceSheet.Id == id && priceSheet.VendorId == vendorId,
                cancellationToken);
        if (sheet is null)
            return NotFound();

        try
        {
            sheet.Submit(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            TempData["StatusMessage"] = "Price sheet submitted for review.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] = "This price sheet changed while you were submitting it. Refresh and try again.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<int?> GetVendorIdAsync() =>
        (await userManager.GetUserAsync(User))?.VendorId;
}
