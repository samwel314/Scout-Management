using Microsoft.EntityFrameworkCore;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Application.Abstractions.Persistence
{
    public interface IScoutManagementDbContext
    {
        DbSet<Stage> Stages { get; }
        DbSet<Child> Children { get; }

        DbSet<Session> Sessions { get; }
        DbSet<Activity> Activities { get; }
        DbSet<Attendance> Attendances { get; }
        DbSet<ChildActivity> ChildActivities { get; }
        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}
