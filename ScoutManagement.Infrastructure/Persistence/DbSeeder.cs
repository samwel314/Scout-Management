
using Microsoft.EntityFrameworkCore;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Infrastructure.Persistence;

public static class DbSeeder
{
    private static readonly string[] DefaultStages =
    [
        "كشافه",
        "متقدم",
        "أشبال",
        "زهرات",
        "براعم",
        "مرشدات",
        "رائدات",
        "جوالة"
    ];

    public static async Task SeedAsync(
        ScoutManagementDbContext context,
        CancellationToken cancellationToken = default)
    {
        foreach (var name in DefaultStages)
        {
            var exists = await context.Stages
                .AnyAsync(stage => stage.Name == name, cancellationToken);

            if (!exists)
                context.Stages.Add(new Stage(name));
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
