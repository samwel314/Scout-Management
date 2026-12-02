using Microsoft.EntityFrameworkCore;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Application.Abstractions.Persistence
{
    public interface IScoutManagementDbContext
    {
        DbSet<Stage> Stages { get; }
        DbSet<Child> Children { get; }
        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}
