using Microsoft.Extensions.DependencyInjection;
using ScheduleService.Application.Interfaces;
using ScheduleService.Application.Services;

namespace ScheduleService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IScheduleService, ScheduleServiceImpl>();
        return services;
    }
}
