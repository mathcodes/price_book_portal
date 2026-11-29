using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PriceBook.Core.Entities;
using PriceBook.Core.Security;
using PriceBook.Infrastructure.Identity;
using PriceBook.Infrastructure.Persistence;

namespace PriceBook.Web.Controllers;

[Authorize(Roles = Roles.Buyer + "," + Roles.Admin)]
public class BuyerPriceSheetsController(
    PriceBookDbContext db,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var sheets = await db.PriceSheets
            .Where(sheet => sheet.Status == PriceSheetStatus.Submitted)
            .Include(sheet => sheet.Vendor)
            .Include(sheet => sheet.Lines)
            .OrderBy(sheet => sheet.SubmittedUtc)
            .ToListAsync(cancellationToken);

        return View(sheets);
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var sheet = await LoadSheetAsync(id, cancellationToken);
        return sheet is null ? NotFound() : View(sheet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? notes, CancellationToken cancellationToken)
    {
        var sheet = await LoadSheetAsync(id, cancellationToken);
        if (sheet is null)
            return NotFound();
        if (!ValidateReviewNotes(notes))
            return RedirectToAction(nameof(Details), new { id });
        var reviewerUserId = userManager.GetUserId(User);
        if (reviewerUserId is null)
            return Challenge();

        var now = DateTime.UtcNow;
        foreach (var line in sheet.Lines)
        {
            if (line.ProductId is not null)
            {
                var product = line.Product;
                if (product is null || product.VendorId != sheet.VendorId)
                {
                    TempData["ErrorMessage"] = $"The product for SKU {line.Sku} is no longer available. Reject this sheet and ask the vendor to upload it again.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                if (line.PreviousCost != product.CurrentCost)
                {
                    TempData["ErrorMessage"] = $"The current cost for SKU {line.Sku} changed after upload. Reject this sheet and ask the vendor to upload it again.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                product.CurrentCost = line.NewCost;
                product.CostUpdatedUtc = now;
                if (line.Description is not null)
                    product.Description = line.Description;
            }
            else
            {
                var skuAlreadyExists = await db.Products.AnyAsync(
                    product => product.VendorId == sheet.VendorId &&
                               product.Sku == line.Sku,
                    cancellationToken);
                if (skuAlreadyExists)
                {
                    TempData["ErrorMessage"] = $"SKU {line.Sku} was added after upload. Reject this sheet and ask the vendor to upload it again.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                var product = new Product
                {
                    VendorId = sheet.VendorId,
                    Sku = line.Sku,
                    Description = line.Description!,
                    UnitOfMeasure = line.UnitOfMeasure,
                    CurrentCost = line.NewCost,
                    CostUpdatedUtc = now
                };
                line.Product = product;
                db.Products.Add(product);
            }
        }

        try
        {
            sheet.Approve(reviewerUserId, now, notes);
            await db.SaveChangesAsync(cancellationToken);
            TempData["StatusMessage"] = "Price sheet approved and catalog costs updated.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] = "This price sheet or product changed during review. Reload the sheet before deciding again.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? notes, CancellationToken cancellationToken)
    {
        var sheet = await LoadSheetAsync(id, cancellationToken);
        if (sheet is null)
            return NotFound();
        if (!ValidateReviewNotes(notes, required: true))
            return RedirectToAction(nameof(Details), new { id });
        var reviewerUserId = userManager.GetUserId(User);
        if (reviewerUserId is null)
            return Challenge();

        try
        {
            sheet.Reject(reviewerUserId, DateTime.UtcNow, notes!);
            await db.SaveChangesAsync(cancellationToken);
            TempData["StatusMessage"] = "Price sheet rejected.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["ErrorMessage"] = exception.Message;
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] = "This price sheet changed during review. Reload it before deciding again.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private Task<PriceSheet?> LoadSheetAsync(int id, CancellationToken cancellationToken) =>
        db.PriceSheets
            .Include(sheet => sheet.Vendor)
            .Include(sheet => sheet.Lines)
            .ThenInclude(line => line.Product)
            .SingleOrDefaultAsync(sheet => sheet.Id == id, cancellationToken);

    private bool ValidateReviewNotes(string? notes, bool required = false)
    {
        if ((required && string.IsNullOrWhiteSpace(notes)) || (notes?.Length ?? 0) > 2000)
        {
            TempData["ErrorMessage"] = required
                ? "Enter a reason of 2,000 characters or fewer."
                : "Review notes must be 2,000 characters or fewer.";
            return false;
        }

        return true;
    }
}
