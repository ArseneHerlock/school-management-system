using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.AuthService.Application.DTOs;
using SchoolManagementSystem.AuthService.Application.Interfaces;
using SchoolManagementSystem.Messaging;

namespace SchoolManagementSystem.AuthService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IRabbitMqEventPublisher _eventPublisher;

        public AuthController(IAuthService authService, IRabbitMqEventPublisher eventPublisher)
        {
            _authService = authService;
            _eventPublisher = eventPublisher;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var result = await _authService.LoginAsync(request);
            if (result == null)
            {
                return Unauthorized(new
                {
                    message = "Invalid Username and Password."
                });
            }
            return Ok(result);
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetCurrentUser()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value;

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(new { message = "User identity not found in token." });
            }

            var user = await _authService.GetUserByIdAsync(userId);
            if (user is null)
            {
                var userName = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value ?? string.Empty;
                var roles = User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(c => c.Value).ToList();
                return Ok(new
                {
                    id = userId,
                    userName = userName,
                    roles = roles
                });
            }

            return Ok(user);
        }

        [HttpGet("users")]
        [Authorize(Roles = "ADMIN,Admin")]
        public async Task<IActionResult> GetUsers(
            [FromQuery] int? page = null,
            [FromQuery] int? pageSize = null,
            [FromQuery] string? search = null,
            [FromQuery] string? role = null)
        {
            var users = await _authService.GetUsersAsync();
            IEnumerable<UserSummaryDto> filtered = users;

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                filtered = filtered.Where(u =>
                    u.UserName.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                    (u.Email != null && u.Email.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                    u.Id.Contains(s, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(role))
            {
                filtered = filtered.Where(u => u.Roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)));
            }

            var list = filtered.ToList();

            if (page.HasValue || pageSize.HasValue)
            {
                var p = Math.Max(1, page ?? 1);
                var ps = Math.Clamp(pageSize ?? 20, 1, 100);
                var total = list.Count;
                var pagedItems = list.Skip((p - 1) * ps).Take(ps).ToList();
                return Ok(new
                {
                    items = pagedItems,
                    totalCount = total,
                    page = p,
                    pageSize = ps,
                    totalPages = (int)Math.Ceiling(total / (double)ps)
                });
            }

            return Ok(list);
        }

        [HttpGet("users/{userId}")]
        [Authorize(Roles = "ADMIN,Admin")]
        public async Task<IActionResult> GetUserById(string userId)
        {
            var user = await _authService.GetUserByIdAsync(userId);
            if (user is null)
            {
                return NotFound(new { message = $"User with ID '{userId}' was not found." });
            }
            return Ok(user);
        }

        [HttpPost("users")]
        [Authorize(Roles = "ADMIN,Admin")]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
        {
            try
            {
                var result = await _authService.CreateUserAsync(request);

                await _eventPublisher.PublishAsync("auth.user-created", new
                {
                    userId = result.UserId,
                    userName = result.UserName,
                    email = result.Email,
                    role = result.Role
                });

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }

        [HttpPut("users/{userId}/role")]
        [Authorize(Roles = "ADMIN,Admin")]
        public async Task<IActionResult> ChangeRole(string userId, [FromBody] string role)
        {
            var result = await _authService.ChangeRoleAsync(userId, role);

            if (!result)
            {
                return BadRequest(new
                {
                    message = "Unable to change user role."
                });
            }

            await _eventPublisher.PublishAsync("auth.user-role-changed", new
            {
                userId = userId,
                newRole = role
            });

            return Ok(new
            {
                message = "User role changed successfully."
            });
        }

        [HttpPut("users/{userId}/status")]
        [Authorize(Roles = "ADMIN,Admin")]
        public async Task<IActionResult> ChangeStatus(string userId, [FromBody] string status)
        {
            var result = await _authService.ChangeStatusAsync(userId, status);

            if (!result)
            {
                return BadRequest(new
                {
                    message = "Unable to change user status."
                });
            }

            await _eventPublisher.PublishAsync("auth.user-status-changed", new
            {
                userId = userId,
                status = status
            });

            return Ok(new
            {
                message = "User status changed successfully."
            });
        }

        [HttpPut("users/{userId}/deactivate")]
        [Authorize(Roles = "ADMIN,Admin")]
        public async Task<IActionResult> DeactivateUser(string userId)
        {
            var user = await _authService.GetUserByIdAsync(userId);
            if (user is null)
            {
                return NotFound(new { message = $"User with ID '{userId}' was not found." });
            }

            var result = await _authService.DeactivateUserAsync(userId);
            if (!result)
            {
                return BadRequest(new { message = "Unable to deactivate user." });
            }

            await _eventPublisher.PublishAsync("auth.user-status-changed", new
            {
                userId = userId,
                status = "InActive"
            });

            return Ok(new { message = "User deactivated successfully." });
        }

        [HttpDelete("users/{userId}")]
        [Authorize(Roles = "ADMIN,Admin")]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            var user = await _authService.GetUserByIdAsync(userId);
            if (user is null)
            {
                return NotFound(new { message = $"User with ID '{userId}' was not found." });
            }

            var result = await _authService.DeleteUserAsync(userId);
            if (!result)
            {
                return BadRequest(new { message = "Unable to delete user." });
            }

            await _eventPublisher.PublishAsync("auth.user-status-changed", new
            {
                userId = userId,
                status = "Deleted"
            });

            return Ok(new { message = "User deleted successfully." });
        }

        [HttpPut("users/{userId}/password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword(string userId, [FromBody] ChangePasswordRequest request)
        {
            var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value;

            if (currentUserId != userId &&
                !User.IsInRole("ADMIN") &&
                !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            var result = await _authService.ChangePasswordAsync(userId, request);

            if (!result)
            {
                return BadRequest(new
                {
                    message = "Unable to change password."
                });
            }

            await _eventPublisher.PublishAsync("auth.password-changed", new
            {
                userId = userId,
                reason = "user_change"
            });

            return Ok(new
            {
                message = "Password changed successfully."
            });
        }

        [HttpPut("users/{userId}/reset-password")]
        [Authorize(Roles = "ADMIN,Admin")]
        public async Task<IActionResult> ResetPassword(string userId, [FromBody] ResetPasswordRequest request)
        {
            var result = await _authService.ResetPasswordAsync(userId, request);

            if (!result)
            {
                return BadRequest(new
                {
                    message = "Unable to reset password."
                });
            }

            await _eventPublisher.PublishAsync("auth.password-changed", new
            {
                userId = userId,
                reason = "admin_reset"
            });

            return Ok(new
            {
                message = "Password reset successfully."
            });
        }

        [HttpPost("change-initial-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ChangeInitialPassword([FromBody] ChangeInitialPasswordRequest request)
        {
            var authorizationHeader = Request.Headers.Authorization.ToString();

            if (string.IsNullOrWhiteSpace(authorizationHeader) ||
                !authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return Unauthorized(new
                {
                    message = "Password change token is required."
                });
            }

            var token = authorizationHeader["Bearer ".Length..].Trim();
            var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
            System.IdentityModel.Tokens.Jwt.JwtSecurityToken jwt;

            try
            {
                jwt = handler.ReadJwtToken(token);
            }
            catch
            {
                return Unauthorized(new
                {
                    message = "Invalid password change token."
                });
            }

            var tokenType = jwt.Claims
                .FirstOrDefault(c => c.Type == "token_type")
                ?.Value;

            if (tokenType != "password_change")
            {
                return Unauthorized(new
                {
                    message = "Invalid password change token."
                });
            }

            var userId = jwt.Claims
                .FirstOrDefault(c => c.Type == System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)
                ?.Value;

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(new
                {
                    message = "Invalid password change token."
                });
            }

            var result = await _authService.ChangeInitialPasswordAsync(userId, token, request);

            if (!result)
            {
                return BadRequest(new
                {
                    message = "Unable to change initial password."
                });
            }

            await _eventPublisher.PublishAsync("auth.password-changed", new
            {
                userId = userId,
                reason = "initial_change"
            });

            return Ok(new
            {
                message = "Initial password changed successfully."
            });
        }
    }
}
