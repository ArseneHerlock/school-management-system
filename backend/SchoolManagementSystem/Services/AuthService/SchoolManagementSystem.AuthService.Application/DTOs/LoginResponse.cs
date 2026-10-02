using System;
using System.Collections.Generic;
using System.Text;

namespace SchoolManagementSystem.AuthService.Application.DTOs
{
    public class LoginResponse
    {
        public string? AccessToken { get; set; }

        public string? PasswordChangeToken { get; set; }

        public DateTime ExpiresAt { get; set; }

        public bool RequiresPasswordChange { get; set; }
    }
}
