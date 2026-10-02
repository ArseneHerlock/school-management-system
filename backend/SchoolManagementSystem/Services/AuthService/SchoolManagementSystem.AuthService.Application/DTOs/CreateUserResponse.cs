using System;
using System.Collections.Generic;
using System.Text;

namespace SchoolManagementSystem.AuthService.Application.DTOs
{
    public class CreateUserResponse
    {
        public string UserId { get; set; } = string.Empty;

        public string UserName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;
    }
}
