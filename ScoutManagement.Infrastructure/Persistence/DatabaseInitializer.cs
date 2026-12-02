
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ScoutManagement.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider serviceProvider)
    {
        await using var scope = serviceProvider.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ScoutManagementDbContext>();

        var logger = scope.ServiceProvider
            .GetRequiredService<ILogger<ScoutManagementDbContext>>();

        try
        {
            logger.LogInformation("Applying database migrations...");

            await context.Database.MigrateAsync();

            logger.LogInformation("Database migrations applied successfully.");

            await DbSeeder.SeedAsync(context);

            logger.LogInformation("Database seeding completed successfully.");
        }
        catch (Exception exception)
        {
            logger.LogCritical(
                exception,
                "An error occurred while initializing the database.");

            throw;
        }
    }
}
