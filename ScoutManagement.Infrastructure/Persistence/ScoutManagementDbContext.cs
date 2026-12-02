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
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(ScoutManagementDbContext).Assembly);
        }
    }
}
