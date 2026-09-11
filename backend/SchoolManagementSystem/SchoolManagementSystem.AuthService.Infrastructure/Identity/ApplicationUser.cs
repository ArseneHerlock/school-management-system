using Microsoft.AspNetCore.Identity;
using SchoolManagementSystem.AuthService.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SchoolManagementSystem.AuthService.Infrastructure.Identity
{
    public class ApplicationUser:IdentityUser
    {
        public AccountStatus Status { get; set; } = AccountStatus.Active;
        public string? AvatarId { get; set; }
        public bool MustChangePassword { get; set; } = false;
    }
}
