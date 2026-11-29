namespace PriceBook.Core.Security;

/// <summary>Application roles. Use these constants in [Authorize(Roles = ...)] instead of string literals.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Buyer = "Buyer";
    public const string Vendor = "Vendor";

    public static readonly IReadOnlyList<string> All = [Admin, Buyer, Vendor];
}
