using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SchoolManagementSystem.Contracts.Protos;
using StudentService.Application.Interfaces;
using StudentService.Infrastructure.Data;
using StudentService.Infrastructure.GrpcClients;

namespace StudentService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var rawConnStr = configuration.GetConnectionString("StudentDatabase")
                         ?? configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(rawConnStr))
        {
            throw new InvalidOperationException(
                "Connection string 'StudentDatabase' is not configured. " +
                "Please configure Neon PostgreSQL connection string in appsettings.json or environment variables.");
        }

        var effectiveConnStr = NormalizePostgreSqlConnectionString(rawConnStr);

        services.AddDbContext<StudentDbContext>(options =>
            options.UseNpgsql(effectiveConnStr, b =>
                b.MigrationsAssembly(typeof(StudentDbContext).Assembly.FullName)));

        services.AddScoped<IStudentDbContext>(provider => provider.GetRequiredService<StudentDbContext>());

        // Register gRPC Client for ParentService
        var parentServiceUrl = configuration["GrpcSettings:ParentServiceUrl"] ?? "http://localhost:5051";
        services.AddGrpcClient<ParentProtoService.ParentProtoServiceClient>(options =>
        {
            options.Address = new Uri(parentServiceUrl);
        });

        services.AddScoped<IParentGrpcClient, ParentGrpcClient>();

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
