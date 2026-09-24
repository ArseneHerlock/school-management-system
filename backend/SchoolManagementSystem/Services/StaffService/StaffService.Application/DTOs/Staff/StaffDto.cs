using StaffService.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Application.DTOs.Staff
{
    public class StaffDto
    {
        public Guid StaffId { get; set; }

        public Guid UserId { get; set; }

        public string StaffCode { get; set; } = null!;

        public string FullName { get; set; } = null!;

        public DateOnly DateOfBirth { get; set; }

        public Gender Gender { get; set; }

        public string NationalId { get; set; } = null!;

        public string PhoneNumber { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string Address { get; set; } = null!;

        public Guid PositionId { get; set; }

        public ContractType ContractType { get; set; }

        public DateOnly HireDate { get; set; }

        public string? ProfessionalQualification { get; set; }

        public string? Major { get; set; }

        public StaffStatus Status { get; set; }
    }
}
