using CommunicationService.Application.Interfaces;
using CommunicationService.Infrastructure.Messaging;
using CommunicationService.Infrastructure.Persistence;
using CommunicationService.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Infrastructure.DependencyInjection
{
    public static class InfrastructureServiceRegistration
    {
        public static IServiceCollection AddInfrastructure( this IServiceCollection services,IConfiguration configuration)
        {
            services.AddDbContext<CommunicationDbContext>(options => options.UseNpgsql(configuration.GetConnectionString("CommunicationDatabase")));
            services.AddScoped<IMessageConversationRepository, MessageConversationRepository>();
            services.AddScoped<IMessageEventPublisher, RabbitMqMessageEventPublisher>();
            services.AddScoped<IMessageRepository, MessageRepository>();
            // Đọc cấu hình RabbitMQ từ appsettings.json.
            services.Configure<RabbitMqOptions>(
                configuration.GetSection("RabbitMQ"));

            // Connection RabbitMQ được dùng chung.
            services.AddSingleton<RabbitMqConnection>();

            // Publisher dùng để phát event.
            services.AddScoped<
                IMessageEventPublisher,
                RabbitMqMessageEventPublisher>();

            // Consumer xử lý event.
            services.AddScoped<MessageSentConsumer>();

            // BackgroundService duy trì RabbitMQ Consumer.
            services.AddHostedService<RabbitMqConsumerHostedService>();


            // JWT Service
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateIssuerSigningKey = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,

                    ValidIssuer = configuration["Jwt:Issuer"],
                    ValidAudience = configuration["Jwt:Audience"],

                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT signing key is not configured."))),
                    RoleClaimType = System.Security.Claims.ClaimTypes.Role,
                    NameClaimType = System.Security.Claims.ClaimTypes.Name
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];

                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken) &&
                            path.StartsWithSegments("/hubs/chat"))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });
            services.AddAuthorization();

            return services;
        }
    }
}
