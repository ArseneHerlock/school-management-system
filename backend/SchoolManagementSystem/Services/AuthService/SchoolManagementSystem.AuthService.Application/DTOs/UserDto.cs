using System;
using System.Collections.Generic;

namespace SchoolManagementSystem.AuthService.Application.DTOs
{
    public class UserDto
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string Status { get; set; } = string.Empty;
        public bool MustChangePassword { get; set; }
        public List<string> Roles { get; set; } = new();
    }
}
