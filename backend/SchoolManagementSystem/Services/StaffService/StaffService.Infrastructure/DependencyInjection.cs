using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StaffService.Application.Interfaces;
using StaffService.Infrastructure.Persistence;
using StaffService.Infrastructure.Repositories;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddDbContext<StaffDbContext>(options =>
                options.UseNpgsql(
                    configuration.GetConnectionString("StaffDatabase")));

            services.AddScoped<IStaffRepository, StaffRepository>();
            services.AddScoped<IPositionRepository, PositionRepository>();
            services.AddScoped<IAssignmentRepository, AssignmentRepository>();

            return services;
        }
    }
}
