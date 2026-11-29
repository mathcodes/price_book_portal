namespace PriceBook.Core.Entities;

/// <summary>
/// A batch of proposed cost changes uploaded by a vendor. The workflow rules live here,
/// in the domain, so controllers can't put a sheet into an invalid state.
/// </summary>
public class PriceSheet
{
    public int Id { get; set; }

    public int VendorId { get; set; }
    public Vendor? Vendor { get; set; }

    public required string OriginalFileName { get; set; }

    /// <summary>Date the new costs take effect.</summary>
    public DateOnly EffectiveDate { get; set; }

    public PriceSheetStatus Status { get; private set; } = PriceSheetStatus.Draft;

    public required string UploadedByUserId { get; set; }
    public DateTime UploadedUtc { get; set; }

    public DateTime? SubmittedUtc { get; private set; }

    public string? ReviewedByUserId { get; private set; }
    public DateTime? ReviewedUtc { get; private set; }
    public string? ReviewNotes { get; private set; }

    /// <summary>Optimistic concurrency token, so two buyers can't review the same sheet at once.</summary>
    public byte[] RowVersion { get; set; } = [];

    public ICollection<PriceSheetLine> Lines { get; } = [];

    public bool HasErrors => Lines.Any(l => l.ValidationError is not null);

    public void Submit(DateTime utcNow)
    {
        EnsureStatus(PriceSheetStatus.Draft, "submit");

        if (Lines.Count == 0)
            throw new InvalidOperationException("A price sheet must have at least one line before it can be submitted.");

        if (HasErrors)
            throw new InvalidOperationException("Fix the lines with validation errors before submitting.");

        Status = PriceSheetStatus.Submitted;
        SubmittedUtc = utcNow;
    }

    public void Approve(string reviewerUserId, DateTime utcNow, string? notes = null)
    {
        EnsureStatus(PriceSheetStatus.Submitted, "approve");
        ArgumentException.ThrowIfNullOrWhiteSpace(reviewerUserId);

        Status = PriceSheetStatus.Approved;
        ReviewedByUserId = reviewerUserId;
        ReviewedUtc = utcNow;
        ReviewNotes = notes;
    }

    public void Reject(string reviewerUserId, DateTime utcNow, string notes)
    {
        EnsureStatus(PriceSheetStatus.Submitted, "reject");
        ArgumentException.ThrowIfNullOrWhiteSpace(reviewerUserId);

        if (string.IsNullOrWhiteSpace(notes))
            throw new InvalidOperationException("A reason is required when rejecting a price sheet.");

        Status = PriceSheetStatus.Rejected;
        ReviewedByUserId = reviewerUserId;
        ReviewedUtc = utcNow;
        ReviewNotes = notes;
    }

    private void EnsureStatus(PriceSheetStatus expected, string action)
    {
        if (Status != expected)
            throw new InvalidOperationException($"Cannot {action} a price sheet that is {Status}; it must be {expected}.");
    }
}
