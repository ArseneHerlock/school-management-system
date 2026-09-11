using Microsoft.Extensions.DependencyInjection;
using StudentService.Application.Interfaces;
using StudentService.Application.Services;

namespace StudentService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IStudentService, StudentServiceImpl>();
        services.AddScoped<IParentService, ParentServiceImpl>();
        services.AddScoped<IStudentParentService, StudentParentServiceImpl>();

        return services;
    }
}
