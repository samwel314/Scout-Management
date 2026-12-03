using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ScoutManagement.Application.Activities.Interfaces;
using ScoutManagement.Application.Activities.Services;
using ScoutManagement.Application.Children.Interfaces;
using ScoutManagement.Application.Children.Services;
using ScoutManagement.Application.Sessions.Interfaces;
using ScoutManagement.Application.Sessions.Services;
using ScoutManagement.Application.Settings;
using ScoutManagement.Application.Stages.Interfaces;
using ScoutManagement.Application.Stages.Services;


namespace ScoutManagement.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddScoped<IStageService, StageService>();
            services.AddScoped<IChildService, ChildService>();
            services.AddScoped<IActivityService, ActivityService>();
            services.AddScoped<ISessionService, SessionService>();
            services.AddScoped<ISessionAttendanceService, SessionAttendanceService>();
            services.AddScoped<ISessionActivityService, SessionActivityService>();
            services.Configure<AttendanceSettings>(configuration.GetSection(AttendanceSettings.SectionName));
            return services;
        }
    }
}
