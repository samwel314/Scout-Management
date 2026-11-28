using Microsoft.EntityFrameworkCore;
using ScoutManagement.Application.Abstractions.Persistence;
using ScoutManagement.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(ScoutManagementDbContext).Assembly);
        }
    }
}
