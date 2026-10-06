using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace SchoolManagementSystem.AuthService.Infrastructure.Identity
{
    public  static class IdentitySeeder
    {
        private static readonly string [] Roles = [
            "ADMIN",
            "PHU_HUYNH",
            "GIAO_VIEN",
            "NHAN_SU"
            ];

        public static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager)
        {
            foreach (var role in Roles)
            {
                if (await roleManager.RoleExistsAsync(role))
                    continue;

                var result = await roleManager.CreateAsync(
                    new IdentityRole(role));

                if (!result.Succeeded)
                {
                    var errors = string.Join(
                        "; ",
                        result.Errors.Select(error => error.Description));

                    throw new InvalidOperationException(
                        $"Failed to create role '{role}': {errors}");
                }
            }
        }

    }
}
