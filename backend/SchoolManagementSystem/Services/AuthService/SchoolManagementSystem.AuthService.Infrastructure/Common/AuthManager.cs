using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SchoolManagementSystem.AuthService.Application.DTOs;
using SchoolManagementSystem.AuthService.Application.Interfaces;
using SchoolManagementSystem.AuthService.Domain.Enums;
using SchoolManagementSystem.AuthService.Infrastructure.Persistence;
using SchoolManagementSystem.BuildingBlocks.Caching;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;

namespace SchoolManagementSystem.AuthService.Infrastructure.Identity
{
    public class AuthManager : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _configuration;
        private readonly IRedisCacheService _cache;
        private readonly AuthDbContext _dbContext;

        public AuthManager(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IConfiguration configuration,
            IRedisCacheService cache,
            AuthDbContext dbContext)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _configuration = configuration;
            _cache = cache;
            _dbContext = dbContext;
        }

        public async Task<IReadOnlyList<UserSummaryDto>> GetUsersAsync()
        {
            return await _cache.GetOrCreateAsync("sms:auth:users:list", async ct =>
            {
                var users = await _dbContext.Users
                    .AsNoTracking()
                    .OrderBy(x => x.UserName)
                    .ToListAsync(ct);

                var userRoles = await (
                    from ur in _dbContext.UserRoles.AsNoTracking()
                    join r in _dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
                    select new { ur.UserId, RoleName = r.Name }
                ).ToListAsync(ct);

                var rolesByUser = userRoles
                    .Where(x => !string.IsNullOrEmpty(x.RoleName))
                    .GroupBy(x => x.UserId)
                    .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(x => x.RoleName!).ToList());

                var result = new List<UserSummaryDto>(users.Count);
                foreach (var user in users)
                {
                    var roles = rolesByUser.TryGetValue(user.Id, out var rList)
                        ? rList
                        : Array.Empty<string>();

                    result.Add(new UserSummaryDto(
                        user.Id,
                        user.UserName ?? string.Empty,
                        user.Email,
                        user.Status.ToString(),
                        user.MustChangePassword,
                        roles));
                }

                return (IReadOnlyList<UserSummaryDto>)result;
            }, TimeSpan.FromMinutes(30));
        }

        public async Task<LoginResponse?> LoginAsync(LoginRequest request)
        {
            var user = await _userManager.FindByNameAsync(request.UserName)
                ?? await _userManager.FindByEmailAsync(request.UserName)
                ?? await _userManager.FindByIdAsync(request.UserName);

            if (user is null)
                return null;

            if (user.Status != AccountStatus.Active)
                return null;

            var passwordValid = await _userManager.CheckPasswordAsync(
                user,
                request.Password);

            if (!passwordValid)
                return null;

            if (user.MustChangePassword)
            {
                var passwordChangeToken = GeneratePasswordChangeToken(user);
                return new LoginResponse
                {
                    AccessToken = null,
                    PasswordChangeToken = passwordChangeToken,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(10),
                    RequiresPasswordChange = true
                };
            }

            var roles = await _userManager.GetRolesAsync(user);

            var key = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException(
                    "JWT signing key is not configured.");

            var issuer = _configuration["Jwt:Issuer"]
                ?? throw new InvalidOperationException(
                    "JWT issuer is not configured.");

            var audience = _configuration["Jwt:Audience"]
                ?? throw new InvalidOperationException(
                    "JWT audience is not configured.");

            var expiresInMinutes =
                _configuration.GetValue<int>("Jwt:ExpiresInMinutes", 60);

            var expiresAt = DateTime.UtcNow.AddMinutes(
                expiresInMinutes);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id),
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Name, user.UserName ?? string.Empty),
                new(ClaimTypes.Role, roles.FirstOrDefault() ?? string.Empty),

                new(
                    "must_change_password",
                    user.MustChangePassword.ToString().ToLowerInvariant())
            };
            foreach (var role in roles)
            {
                claims.Add(new Claim(
                    ClaimTypes.Role,
                    role));
            }

            var signingKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(key));

            var credentials = new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: expiresAt,
                signingCredentials: credentials);

            var accessToken = new JwtSecurityTokenHandler()
                .WriteToken(token);

            return new LoginResponse
            {
                AccessToken = accessToken,
                PasswordChangeToken = null,
                ExpiresAt = expiresAt,
                RequiresPasswordChange = false
            };
        }

        public async Task<CreateUserResponse> CreateUserAsync(CreateUserRequest request)
        {
            var userName = request.PersonId.Trim();

            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new InvalidOperationException(
                    "Person ID is required.");
            }

            if (request.DateOfBirth == default)
            {
                throw new InvalidOperationException(
                    "Date of birth is required.");
            }

            if (await _userManager.FindByNameAsync(userName) is not null)
            {
                throw new InvalidOperationException(
                    "An account already exists for this person.");
            }

            if (!string.IsNullOrWhiteSpace(request.Email) &&
                await _userManager.FindByEmailAsync(request.Email) is not null)
            {
                throw new InvalidOperationException(
                    "An account already exists with this email.");
            }

            var role = request.Role.Trim();

            if (!await _roleManager.RoleExistsAsync(role))
            {
                throw new InvalidOperationException(
                    $"Role '{role}' does not exist.");
            }

            // Initial password = date of birth
            var initialPassword = request.DateOfBirth.ToString("ddMMyyyy");

            var user = new ApplicationUser
            {
                UserName = userName,
                Email = string.IsNullOrWhiteSpace(request.Email)
                    ? null
                    : request.Email.Trim(),
                Status = AccountStatus.Active,
                MustChangePassword = true
            };

            // Hash the initial password directly.
            // This intentionally bypasses the normal password policy
            // because the initial password is generated from date of birth.
            var passwordHasher = new PasswordHasher<ApplicationUser>();

            user.PasswordHash = passwordHasher.HashPassword(
                user,
                initialPassword);

            // IMPORTANT:
            // Do NOT pass initialPassword here.
            var result = await _userManager.CreateAsync(user);

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    result.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"Failed to create account: {errors}");
            }

            var roleResult = await _userManager.AddToRoleAsync(
                user,
                role);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                var errors = string.Join(
                    "; ",
                    roleResult.Errors.Select(error => error.Description));

                throw new InvalidOperationException(
                    $"Failed to assign role: {errors}");
            }

            await _cache.RemoveAsync("sms:auth:users:list");

            return new CreateUserResponse
            {
                UserId = user.Id,
                UserName = user.UserName,
                Email = user.Email ?? string.Empty,
                Role = role
            };
        }

        public async Task<bool> ChangeRoleAsync(string userId, string role)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user is null)
                return false;

            var roleExists = await _roleManager.RoleExistsAsync(role);

            if (!roleExists)
                return false;

            var currentRoles = await _userManager.GetRolesAsync(user);

            if (currentRoles.Count > 0)
            {
                var removeRole = await _userManager.RemoveFromRolesAsync(
                    user,
                    currentRoles);

                if (!removeRole.Succeeded)
                    return false;
            }

            var addRole = await _userManager.AddToRoleAsync(user, role);

            if (addRole.Succeeded)
            {
                await _cache.RemoveAsync($"sms:auth:user:{userId}");
                await _cache.RemoveAsync("sms:auth:users:list");
            }

            return addRole.Succeeded;
        }

        public async Task<bool> ChangeStatusAsync(string userId, string status)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null) return false;

            if (!Enum.TryParse<AccountStatus>(status, true, out var accountStatus))
            {
                return false;
            }
            user.Status = accountStatus;
            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                await _cache.RemoveAsync($"sms:auth:user:{userId}");
                await _cache.RemoveAsync("sms:auth:users:list");
            }

            return result.Succeeded;
        }

        public async Task<bool> ChangePasswordAsync(string userId, ChangePasswordRequest request)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user is null)
                return false;

            var result = await _userManager.ChangePasswordAsync(
                user,
                request.CurrentPassword,
                request.NewPassword);

            if (!result.Succeeded)
                return false;

            user.MustChangePassword = false;

            var updateResult = await _userManager.UpdateAsync(user);

            if (updateResult.Succeeded)
            {
                await _cache.RemoveAsync($"sms:auth:user:{userId}");
            }

            return updateResult.Succeeded;
        }

        public async Task<bool> ResetPasswordAsync(string userId, ResetPasswordRequest request)
        {
            var user = await _userManager.FindByIdAsync(userId)
                ?? await _userManager.FindByNameAsync(userId)
                ?? await _userManager.FindByEmailAsync(userId);

            if (user is null)
                return false;

            var token = await _userManager.GeneratePasswordResetTokenAsync(
                user);

            var result = await _userManager.ResetPasswordAsync(
                user,
                token,
                request.NewPassword);

            if (!result.Succeeded)
                return false;

            user.MustChangePassword = true;

            var updateResult = await _userManager.UpdateAsync(user);

            if (updateResult.Succeeded)
            {
                await _cache.RemoveAsync($"sms:auth:user:{user.Id}");
            }

            return updateResult.Succeeded;
        }


        private string GeneratePasswordChangeToken(ApplicationUser user)
        {
            var key = _configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT signing key is not configured.");
            var issuer = _configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("JWT issuer is not configured.");
            var audience = _configuration["Jwt:Audience"] ?? throw new InvalidOperationException("JWT issuer is not configured.");
            var expiresAt = DateTime.UtcNow.AddMinutes(10);
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub,user.Id),
                new("token_type","password_change"),
                new("security_stamp",user.SecurityStamp?? string.Empty)
            };

            var signingKey = new SymmetricSecurityKey(
        Encoding.UTF8.GetBytes(key));

            var credentials = new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: expiresAt,
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler()
                .WriteToken(token);


        }

        public async Task<bool> ChangeInitialPasswordAsync(string userid, string passwordChangeToken, ChangeInitialPasswordRequest request)
        {
            var handler = new JwtSecurityTokenHandler();
            JwtSecurityToken token;
            try
            {
                token = handler.ReadJwtToken(passwordChangeToken);
            }
            catch
            {
                return false;
            }
            var tokenType = token.Claims.FirstOrDefault(c => c.Type == "token_type")?.Value;
            var tokenUserId = token.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub)?.Value;
            var tokenSecurityStamp = token.Claims.FirstOrDefault(c => c.Type == "security_stamp")?.Value;
            if (tokenType != "password_change")
            {
                return false;
            }
            if (tokenUserId != userid)
            {
                return false;
            }
            var user = await _userManager.FindByIdAsync(userid);
            if (user == null)
            {
                return false;
            }
            if (!user.MustChangePassword)
            {
                return false;
            }
            if (!string.Equals(user.SecurityStamp, tokenSecurityStamp, StringComparison.Ordinal)) return false;

            var key = _configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT signing key is not configured.");

            try
            {
                handler.ValidateToken(passwordChangeToken, new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,

                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,


                    ValidIssuer = _configuration["Jwt:Issuer"],
                    ValidAudience = _configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))

                }, out _);
            }
            catch
            {
                return false;
            }

            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);

            var passwordResult = await _userManager.ResetPasswordAsync(user, resetToken, request.NewPassword);
            if (!passwordResult.Succeeded)
            {
                return false;
            }
            user.MustChangePassword = false;

            var updateResult =
        await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
                return false;

            await _userManager.UpdateSecurityStampAsync(user);

            await _cache.RemoveAsync($"sms:auth:user:{userid}");
            await _cache.RemoveAsync("sms:auth:users:list");

            return true;
        }

        public async Task<UserDto?> GetUserByIdAsync(string userId)
        {
            var cacheKey = $"sms:auth:user:{userId}";
            return await _cache.GetOrCreateAsync(cacheKey, async ct =>
            {
                var user = await _userManager.FindByIdAsync(userId)
                    ?? await _userManager.FindByNameAsync(userId)
                    ?? await _userManager.FindByEmailAsync(userId);

                if (user is null)
                    return null!;

                var roles = await _userManager.GetRolesAsync(user);

                return new UserDto
                {
                    Id = user.Id,
                    UserName = user.UserName ?? string.Empty,
                    Email = user.Email,
                    Status = user.Status.ToString(),
                    MustChangePassword = user.MustChangePassword,
                    Roles = roles.ToList()
                };
            }, TimeSpan.FromMinutes(10));
        }

        public async Task<bool> DeactivateUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null) return false;

            user.Status = AccountStatus.InActive;
            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                await _cache.RemoveAsync($"sms:auth:user:{userId}");
                await _cache.RemoveAsync("sms:auth:users:list");
            }

            return result.Succeeded;
        }

        public async Task<bool> DeleteUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null) return false;

            var result = await _userManager.DeleteAsync(user);

            if (result.Succeeded)
            {
                await _cache.RemoveAsync($"sms:auth:user:{userId}");
                await _cache.RemoveAsync("sms:auth:users:list");
            }

            return result.Succeeded;
        }
    }
}
