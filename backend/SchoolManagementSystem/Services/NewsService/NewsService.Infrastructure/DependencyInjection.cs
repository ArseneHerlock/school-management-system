using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NewsService.Application.Interfaces;
using NewsService.Domain.Interfaces.Repositories;
using NewsService.Infrastructure.Persistence;
using NewsService.Infrastructure.Persistence.Repositories;
using NewsService.Infrastructure.Storage;

namespace NewsService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Database
        services.AddDbContext<NewsDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("NewsDb"),
                npgsql => npgsql.MigrationsAssembly(typeof(NewsDbContext).Assembly.GetName().Name)));

        // Repositories
        services.AddScoped<ITinTucRepository, TinTucRepository>();
        services.AddScoped<IMediaRepository, MediaRepository>();

        // Unit of Work
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // File Storage
        services.AddScoped<IFileStorageService, LocalFileStorageService>();

        return services;
    }
}
