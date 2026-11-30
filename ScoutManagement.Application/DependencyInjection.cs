using Microsoft.Extensions.DependencyInjection;
using ScoutManagement.Application.Stages.Interfaces;
using ScoutManagement.Application.Stages.Services;


namespace ScoutManagement.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services)
        {
            services.AddScoped<IStageService, StageService>();

            return services;
        }
    }
}
