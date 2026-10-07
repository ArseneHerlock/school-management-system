using Microsoft.EntityFrameworkCore;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ScheduleService.Application.Interfaces;
using ScheduleService.Infrastructure.Messaging;
using ScheduleService.Infrastructure.Persistence;

namespace ScheduleService.Infrastructure;

public static class Configuration
{
    public static IServiceCollection AddScheduleInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ScheduleDbContext>(options => options.UseNpgsql(configuration.GetConnectionString("ScheduleDb")));
        services.AddScoped<IScheduleRepository>(sp => sp.GetRequiredService<ScheduleDbContext>());
        services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
        return services;
    }
}
