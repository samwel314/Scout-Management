using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ScoutManagement.Application.Abstractions.Persistence;
using ScoutManagement.Infrastructure.Persistence;
using ScoutManagement.Infrastructure.Settings;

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



            services.Configure<AttendanceSettings>(configuration.GetSection(AttendanceSettings.SectionName));

            return services;
        }
    }
}
