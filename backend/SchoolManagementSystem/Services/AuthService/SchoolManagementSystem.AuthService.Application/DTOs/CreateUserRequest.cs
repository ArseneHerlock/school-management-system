using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace SchoolManagementSystem.AuthService.Application.DTOs
{
    public class CreateUserRequest
    {
        [Required]
        public string PersonId { get; set; } = string.Empty;

        [EmailAddress]
        public string? Email { get; set; }

        [Required]
        public DateTime DateOfBirth { get; set; }

        [Required]
        public string Role { get; set; } = string.Empty;
    }
}
