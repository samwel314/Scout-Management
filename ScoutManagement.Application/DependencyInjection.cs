using Microsoft.Extensions.DependencyInjection;
using ScoutManagement.Application.Children.Interfaces;
using ScoutManagement.Application.Children.Services;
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
            services.AddScoped<IChildService, ChildService>();
            return services;
        }
    }
}
