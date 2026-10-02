using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ScheduleService.Application.Interfaces;
using ScheduleService.Infrastructure.Data;

namespace ScheduleService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var rawConnStr = configuration.GetConnectionString("ScheduleDatabase") 
                         ?? configuration.GetConnectionString("DefaultConnection")
                         ?? configuration.GetConnectionString("StudentDatabase");

        if (string.IsNullOrWhiteSpace(rawConnStr) || rawConnStr.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
        {
            services.AddDbContext<ScheduleDbContext>(options =>
                options.UseInMemoryDatabase("ScheduleDb"));
        }
        else
        {
            var effectiveConnStr = NormalizePostgreSqlConnectionString(rawConnStr);

            services.AddDbContext<ScheduleDbContext>(options =>
                options.UseNpgsql(effectiveConnStr, b => b.MigrationsAssembly(typeof(ScheduleDbContext).Assembly.FullName)));
        }

        services.AddScoped<IScheduleDbContext>(provider => provider.GetRequiredService<ScheduleDbContext>());

        return services;
    }

    private static string NormalizePostgreSqlConnectionString(string connectionString)
    {
        var trimmed = connectionString.Trim();
        if (trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(trimmed);
            var userInfo = uri.UserInfo.Split(':');
            var user = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : "";
            var pass = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "";
            var db = uri.AbsolutePath.TrimStart('/');
            var port = uri.Port > 0 ? uri.Port : 5432;
            return $"Host={uri.Host};Port={port};Database={db};Username={user};Password={pass};SSL Mode=Require;Trust Server Certificate=true;";
        }

        return trimmed;
    }
}
