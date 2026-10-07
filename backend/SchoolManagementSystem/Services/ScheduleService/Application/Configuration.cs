using Microsoft.Extensions.DependencyInjection;
using ScheduleService.Application.Interfaces;
using ScheduleService.Application.Services;

namespace ScheduleService.Application;

public static class Configuration
{
    public static IServiceCollection AddScheduleApplication(this IServiceCollection services)
    {
        services.AddScoped<IScheduleApplicationService, ScheduleApplicationService>();
        return services;
    }
}
