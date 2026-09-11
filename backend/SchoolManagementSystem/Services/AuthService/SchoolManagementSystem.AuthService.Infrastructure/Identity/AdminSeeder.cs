using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using SchoolManagementSystem.AuthService.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SchoolManagementSystem.AuthService.Infrastructure.Identity
{
    public static class AdminSeeder
    {
        public static async Task SeederAsync(UserManager<ApplicationUser> userManager,RoleManager<IdentityRole> roleManager,IConfiguration configuration)
        {
            var userName = configuration["Admin:UserName"] ?? throw new InvalidOperationException("Admin username is not configure.");
            var email = configuration["Admin:Email"] ??  throw new InvalidOperationException("Admin email is not configure.");
            var password = configuration["Admin:Password"] ??  throw new InvalidOperationException("Admin password is not configure.");

            const string role = "ADMIN";
            if(!await roleManager.RoleExistsAsync(role))
            {
                var resultRole = await roleManager.CreateAsync(new IdentityRole(role));
                if (!resultRole.Succeeded)
                {
                    var errors = string.Join(";", resultRole.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to create role '{role}': {errors}");
                }

            }
            var admin = await userManager.FindByNameAsync(userName);
            if (admin is not null) return;
            admin = new ApplicationUser
            {
                UserName = userName,
                Email = email,
                EmailConfirmed = true,
                Status = AccountStatus.Active
            };
            var userResult = await userManager.CreateAsync(admin,password);
            if (!userResult.Succeeded)
            {
                var errors = string.Join(
                "; ",
                userResult.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"Failed to create admin account: {errors}");
            }
            var roleResult = await userManager.AddToRoleAsync(admin, role);
            if (!roleResult.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    roleResult.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"Failed to assign ADMIN role: {errors}");
            }

        }
    }
}
