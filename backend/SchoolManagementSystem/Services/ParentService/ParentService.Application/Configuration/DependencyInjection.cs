using Microsoft.Extensions.DependencyInjection;
using ParentService.Application.Interfaces;
using ParentService.Application.Services;

namespace ParentService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IParentService, ParentServiceImpl>();

        return services;
    }
}
