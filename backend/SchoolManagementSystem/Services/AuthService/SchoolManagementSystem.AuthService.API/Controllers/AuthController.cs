using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.AuthService.Application.DTOs;
using SchoolManagementSystem.AuthService.Application.Interfaces;

namespace SchoolManagementSystem.AuthService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var result = await _authService.LoginAsync(request);
            if (result==null)
            {
                return Unauthorized(new
                {
                    message = "Invalid Username and Password."
                });

            }
            return Ok(result);
        }

        [HttpGet("users")]
        [Authorize(Roles = "ADMIN,Admin")]
        public async Task<IActionResult> GetUsers() => Ok(await _authService.GetUsersAsync());

        [HttpPost("users")]
        [Authorize(Roles = "ADMIN,Admin")]

        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
        {
            try
            {
                var result = await _authService.CreateUserAsync(request);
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
        public async Task<IActionResult> ChangeRole(string userId,[FromBody] string role)
        {
            var result = await _authService.ChangeRoleAsync(
                userId,
                role);

            if (!result)
            {
                return BadRequest(new
                {
                    message = "Unable to change user role."
                });
            }

            return Ok(new
            {
                message = "User role changed successfully."
            });
        }

        [HttpPut("users/{userId}/status")]
        [Authorize(Roles = "ADMIN,Admin")]
        public async Task<IActionResult> ChangeStatus(string userId,[FromBody] string status)
        {
            var result = await _authService.ChangeStatusAsync(
                userId,
                status);

            if (!result)
            {
                return BadRequest(new
                {
                    message = "Unable to change user status."
                });
            }

            return Ok(new
            {
                message = "User status changed successfully."
            });
        }

        [HttpPut("users/{userId}/password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword(string userId, [FromBody] ChangePasswordRequest request)
        {
            var currentUserId = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (currentUserId != userId &&
                !User.IsInRole("ADMIN") &&
                !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            var result = await _authService.ChangePasswordAsync(
                userId,
                request);

            if (!result)
            {
                return BadRequest(new
                {
                    message = "Unable to change password."
                });
            }

            return Ok(new
            {
                message = "Password changed successfully."
            });
        }

        [HttpPut("users/{userId}/reset-password")]
        [Authorize(Roles = "ADMIN,Admin")]
        public async Task<IActionResult> ResetPassword(string userId, [FromBody] ResetPasswordRequest request)
        {
            var result = await _authService.ResetPasswordAsync(
                userId,
                request);

            if (!result)
            {
                return BadRequest(new
                {
                    message = "Unable to reset password."
                });
            }

            return Ok(new
            {
                message = "Password reset successfully."
            });
        }

        [HttpPost("change-initial-password")]
        [AllowAnonymous]

        public async Task<IActionResult> ChangeInitialPassword(
    [FromBody] ChangeInitialPasswordRequest request)
        {
            var authorizationHeader =
                Request.Headers.Authorization.ToString();

            if (string.IsNullOrWhiteSpace(authorizationHeader) ||
                !authorizationHeader.StartsWith(
                    "Bearer ",
                    StringComparison.OrdinalIgnoreCase))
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
                .FirstOrDefault(
                    c => c.Type == System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)
                ?.Value;

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(new
                {
                    message = "Invalid password change token."
                });
            }

            var result = await _authService.ChangeInitialPasswordAsync(
                userId,
                token,
                request);

            if (!result)
            {
                return BadRequest(new
                {
                    message = "Unable to change initial password."
                });
            }

            return Ok(new
            {
                message = "Initial password changed successfully."
            });
        }
    }
}
