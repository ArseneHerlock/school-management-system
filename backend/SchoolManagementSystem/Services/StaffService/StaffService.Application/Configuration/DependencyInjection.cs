using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using StaffService.Application.Interfaces;
using StaffService.Application.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services)
        {
            services.AddValidatorsFromAssemblyContaining<AssemblyMarker>();

            services.AddScoped<IStaffService, Services.StaffService>();
            services.AddScoped<IPositionService, PositionService>();
            services.AddScoped<IAssignmentService, AssignmentService>();

            return services;
        }

        private sealed class AssemblyMarker
        {
        }
    }
}
