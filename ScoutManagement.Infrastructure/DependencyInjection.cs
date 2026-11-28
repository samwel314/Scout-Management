using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ScoutManagement.Application.Abstractions.Persistence;
using ScoutManagement.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace ScoutManagement.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddDbContext<ScoutManagementDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection")));

            services.AddScoped<IScoutManagementDbContext>(provider =>
                provider.GetRequiredService<ScoutManagementDbContext>());

            return services;
        }
    }
}
