using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PriceBook.Infrastructure;
using PriceBook.Infrastructure.Identity;
using PriceBook.Infrastructure.Persistence;
using PriceBook.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Locally the connection string comes from user-secrets; on Azure, from the App Service connection strings.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found. Set it with 'dotnet user-secrets' locally or in App Service configuration on Azure.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services
    .AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.Password.RequiredLength = 10;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<PriceBookDbContext>();

builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<CsvPriceSheetParser>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// On by default in development. The hosted demo turns these on with Database__MigrateOnStartup and
// Database__SeedDemoData, because the role seeding below needs the tables to exist.
if (app.Configuration.GetValue("Database:MigrateOnStartup", app.Environment.IsDevelopment()))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<PriceBookDbContext>();
    await db.Database.MigrateAsync();

    if (app.Configuration.GetValue("Database:SeedDemoData", app.Environment.IsDevelopment()))
        await DemoDataSeeder.SeedAsync(db);
}

await using (var scope = app.Services.CreateAsyncScope())
{
    await IdentitySeeder.SeedAsync(
        scope.ServiceProvider,
        app.Configuration["Seed:AdminEmail"],
        app.Configuration["Seed:AdminPassword"],
        app.Configuration["Seed:VendorEmail"],
        app.Configuration["Seed:VendorPassword"],
        app.Configuration["Seed:VendorCode"] ?? "ACME01");
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();

// Exposed so integration tests can use WebApplicationFactory<Program>.
public partial class Program;
