using Microsoft.EntityFrameworkCore;
using ScoutManagement.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ScoutManagement.Application.Abstractions.Persistence
{
    public interface IScoutManagementDbContext
    {
        DbSet<Stage> Stages { get; }

        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}
