using Microsoft.EntityFrameworkCore;
using ScoutManagement.Application.Abstractions.Persistence;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Infrastructure.Persistence
{
    public sealed class ScoutManagementDbContext : DbContext, IScoutManagementDbContext
    {
        public ScoutManagementDbContext(
            DbContextOptions<ScoutManagementDbContext> options)
            : base(options)
        {
        }

        public DbSet<Stage> Stages => Set<Stage>();
        public DbSet<Child> Children => Set<Child>();

        public DbSet<Session> Sessions => Set<Session>();
        public DbSet<Activity> Activities => Set<Activity>();
        public DbSet<Attendance> Attendances => Set<Attendance>();
        public DbSet<ChildActivity> ChildActivities => Set<ChildActivity>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(ScoutManagementDbContext).Assembly);
        }
    }
}
