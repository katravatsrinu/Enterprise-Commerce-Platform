using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Payment.Infrastructure.Extensions
{
    public static class DbExtension
    {
        public static async Task MigrateDatabaseAsync<TContext>(
            this IServiceProvider serviceProvider)
            where TContext : DbContext
        {
            // Create a dependency injection scope because
            // DbContext is registered as a scoped service.
            await using var scope =
                serviceProvider.CreateAsyncScope();

            var context =
                scope.ServiceProvider
                    .GetRequiredService<TContext>();

            var logger =
                scope.ServiceProvider
                    .GetRequiredService<ILogger<TContext>>();

            try
            {
                logger.LogInformation(
                    "Applying database migrations for {ContextName}.",
                    typeof(TContext).Name);

                // Apply any pending EF Core migrations.
                // This also creates the database if necessary.
                await context.Database.MigrateAsync();

                logger.LogInformation(
                    "Database migrations completed for {ContextName}.",
                    typeof(TContext).Name);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Database migration failed for {ContextName}.",
                    typeof(TContext).Name);

                // Stop application startup when the database
                // cannot be migrated successfully.
                throw;
            }
        }
    }
}