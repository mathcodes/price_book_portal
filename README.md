# Price Book Portal

Vendors upload price changes as a CSV. Buyers review them, and approved sheets update the product catalog. Built with ASP.NET Core MVC on .NET 10, EF Core and SQL Server.

## How it works

1. A **vendor** uploads a CSV with `Sku`, `Description`, `UnitOfMeasure` and `NewCost` columns (up to 5 MB and 5,000 rows).
2. Each row is checked: duplicate SKUs, bad costs, wrong units and missing descriptions are reported by line. A sheet with errors can't be submitted.
3. The vendor submits the sheet, and a **buyer** approves it or rejects it with a reason.
4. Approval updates product costs. If a cost changed after the upload, approval stops instead of overwriting it.

## Design

| Project | Contents |
| --- | --- |
| `PriceBook.Core` | Entities and workflow rules (Draft → Submitted → Approved or Rejected). No framework references. |
| `PriceBook.Infrastructure` | EF Core context, configurations, migrations, Identity users and seeding |
| `PriceBook.Web` | MVC controllers and views, CSV parsing and validation |
| `PriceBook.Tests` | Unit tests for the workflow and the CSV parser |

- **Workflow rules live in the entity**, so a controller can't approve a draft.
- **Row versions** stop two buyers from reviewing the same sheet at once.
- **Vendors only see their own sheets.** Every vendor query filters on the signed-in user's vendor.
- **Retries on transient SQL errors** cover Azure SQL's serverless tier waking up.

## Run it locally

You need the .NET 10 SDK and a SQL Server.

```bash
cd src/PriceBook.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your connection string>"
dotnet user-secrets set "Seed:AdminEmail" "<email>"
dotnet user-secrets set "Seed:AdminPassword" "<password>"
dotnet user-secrets set "Seed:VendorEmail" "<email>"
dotnet user-secrets set "Seed:VendorPassword" "<password>"
dotnet run
```

In development the app creates its tables and demo data on startup.

## Host it on Azure

Create an App Service (.NET 10) and an Azure SQL database, then set:

| Setting | Value |
| --- | --- |
| Connection string `DefaultConnection` (type SQLAzure) | Your Azure SQL connection string |
| `Database__MigrateOnStartup` | `true` |
| `Database__SeedDemoData` | `true` for a demo, otherwise leave it out |
| `Seed__AdminEmail`, `Seed__AdminPassword` | First admin account |
| `Seed__VendorEmail`, `Seed__VendorPassword` | Optional demo vendor account |

## Tests

```bash
dotnet test
```

CI also starts the app in production mode against an empty SQL Server.
