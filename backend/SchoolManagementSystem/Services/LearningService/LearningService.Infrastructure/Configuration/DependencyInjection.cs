using LearningService.Application.Interfaces;
using LearningService.Infrastructure.Messaging;
using LearningService.Infrastructure.Grpc;
using SchoolManagementSystem.Contracts.Protos;
using LearningService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LearningService.Infrastructure.Configuration;

public static class DependencyInjection
{
    public static IServiceCollection AddLearningInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<LearningDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("LearningDatabase")));
        services.AddScoped<ILearningDbContext>(sp => sp.GetRequiredService<LearningDbContext>());
        services.AddSingleton<RabbitMqEventPublisher>();
        services.AddSingleton<IRabbitMqEventPublisher>(sp => sp.GetRequiredService<RabbitMqEventPublisher>());
        services.AddGrpcClient<ParentProtoService.ParentProtoServiceClient>(o =>
            o.Address = new Uri(configuration["Grpc:ParentAddress"] ?? "http://localhost:5052"));
        services.AddGrpcClient<StudentAccessProtoService.StudentAccessProtoServiceClient>(o =>
            o.Address = new Uri(configuration["Grpc:StudentAddress"] ?? "http://localhost:6050"));
        services.AddScoped<IChildOwnershipVerifier, GrpcChildOwnershipVerifier>();
        return services;
    }
}
