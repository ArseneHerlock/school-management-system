using Microsoft.Extensions.DependencyInjection;
using SchoolManagementSystem.AuthService.Application.Interfaces;
using SchoolManagementSystem.AuthService.Infrastructure.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace SchoolManagementSystem.AuthService.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services)
        {
            services.AddScoped<IAuthService, AuthManager>();
            return services;
        }
    }
}
