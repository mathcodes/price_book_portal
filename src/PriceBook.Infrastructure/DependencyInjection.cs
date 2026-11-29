using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PriceBook.Infrastructure.Persistence;

namespace PriceBook.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers the EF Core DbContext against SQL Server (local Docker or Azure SQL).</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<PriceBookDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                // Azure SQL's free serverless tier auto-pauses; the first query after a pause
                // fails while it resumes. Retrying transient errors handles that cleanly.
                sql.EnableRetryOnFailure(maxRetryCount: 6, maxRetryDelay: TimeSpan.FromSeconds(30), errorNumbersToAdd: null);
            }));

        return services;
    }
}
