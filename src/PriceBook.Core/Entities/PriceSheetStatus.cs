namespace PriceBook.Core.Entities;

/// <summary>Lifecycle of an uploaded price sheet: Draft → Submitted → Approved | Rejected.</summary>
public enum PriceSheetStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Rejected = 3
}
