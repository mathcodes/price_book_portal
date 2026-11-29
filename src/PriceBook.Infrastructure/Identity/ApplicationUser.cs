using Microsoft.AspNetCore.Identity;
using PriceBook.Core.Entities;

namespace PriceBook.Infrastructure.Identity;

/// <summary>Identity user extended with a display name and, for vendor users, the vendor they belong to.</summary>
public class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }

    /// <summary>Set for users in the Vendor role; scopes what they can see to their own vendor.</summary>
    public int? VendorId { get; set; }
    public Vendor? Vendor { get; set; }
}
