using SchoolManagementSystem.AuthService.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Text;

namespace SchoolManagementSystem.AuthService.Application.Interfaces
{
    public interface IAuthService
    {
        Task<LoginResponse?> LoginAsync(LoginRequest loginRequest);
        Task<IReadOnlyList<UserSummaryDto>> GetUsersAsync();
        Task<CreateUserResponse> CreateUserAsync(CreateUserRequest createUserRequest);
        Task<bool> ChangeRoleAsync(string UserId, string role);
        Task<bool> ChangeStatusAsync(string userId, string status);
        Task<bool> ChangePasswordAsync(string userId, ChangePasswordRequest passwordRequest);
        Task<bool> ResetPasswordAsync(string userId, ResetPasswordRequest request);
        Task<bool> ChangeInitialPasswordAsync(string userid,string passwordChangeToken,ChangeInitialPasswordRequest request);
        Task<UserDto?> GetUserByIdAsync(string userId);
        Task<bool> DeactivateUserAsync(string userId);
        Task<bool> DeleteUserAsync(string userId);
    }
}
