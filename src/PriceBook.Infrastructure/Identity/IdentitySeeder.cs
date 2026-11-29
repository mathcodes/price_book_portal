using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PriceBook.Core.Security;
using PriceBook.Infrastructure.Persistence;

namespace PriceBook.Infrastructure.Identity;

/// <summary>Creates the application roles and, if configured, an initial admin account. Safe to run repeatedly.</summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        string? adminEmail,
        string? adminPassword,
        string? vendorEmail,
        string? vendorPassword,
        string vendorCode)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(IdentitySeeder));
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded)
                    throw new InvalidOperationException(
                        $"Could not create role '{role}': " + string.Join("; ", result.Errors.Select(e => e.Description)));
                logger.LogInformation("Created role {Role}", role);
            }
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        if (string.IsNullOrWhiteSpace(adminEmail) && string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogWarning("Seed:AdminEmail / Seed:AdminPassword not set; skipping admin user creation.");
        }
        else
        {
            EnsureBothCredentialsPresent(adminEmail, adminPassword, "Seed:AdminEmail and Seed:AdminPassword");
            var admin = await FindOrCreateUserAsync(userManager, adminEmail!, adminPassword!, "Administrator");
            await EnsureRoleAsync(userManager, admin, Roles.Admin);
        }

        if (string.IsNullOrWhiteSpace(vendorEmail) && string.IsNullOrWhiteSpace(vendorPassword))
            return;

        EnsureBothCredentialsPresent(vendorEmail, vendorPassword, "Seed:VendorEmail and Seed:VendorPassword");

        var db = services.GetRequiredService<PriceBookDbContext>();
        var vendor = await db.Vendors.SingleOrDefaultAsync(v => v.Code == vendorCode);
        if (vendor is null || !vendor.IsActive)
            throw new InvalidOperationException($"Active vendor '{vendorCode}' was not found; configure Seed:VendorCode for an existing vendor.");

        var vendorUser = await FindOrCreateUserAsync(userManager, vendorEmail!, vendorPassword!, $"{vendor.Name} user");
        if (vendorUser.VendorId is not null && vendorUser.VendorId != vendor.Id)
            throw new InvalidOperationException($"Seeded vendor user '{vendorEmail}' is already assigned to a different vendor.");

        if (vendorUser.VendorId != vendor.Id)
        {
            vendorUser.VendorId = vendor.Id;
            var update = await userManager.UpdateAsync(vendorUser);
            if (!update.Succeeded)
                throw new InvalidOperationException(
                    "Could not assign vendor to seeded user: " + string.Join("; ", update.Errors.Select(e => e.Description)));
        }

        await EnsureRoleAsync(userManager, vendorUser, Roles.Vendor);
    }

    private static void EnsureBothCredentialsPresent(string? email, string? password, string settingNames)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException($"Configure both {settingNames} or leave both unset.");
    }

    private static async Task<ApplicationUser> FindOrCreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string displayName)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is not null)
            return user;

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = displayName
        };
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Could not create seeded user '{email}': " + string.Join("; ", result.Errors.Select(e => e.Description)));

        return user;
    }

    private static async Task EnsureRoleAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser user,
        string role)
    {
        if (await userManager.IsInRoleAsync(user, role))
            return;

        var result = await userManager.AddToRoleAsync(user, role);
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Could not assign role '{role}' to '{user.Email}': " + string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
