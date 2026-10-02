using FluentValidation;
using StaffService.Application.DTOs.Staff;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Application.Validation
{
    public class UpdateStaffRequestValidator
    : AbstractValidator<UpdateStaffRequest>
    {
        public UpdateStaffRequestValidator()
        {
            RuleFor(x => x.UserId)
                .NotEmpty();

            RuleFor(x => x.StaffCode)
                .NotEmpty()
                .MaximumLength(20);

            RuleFor(x => x.FullName)
                .NotEmpty()
                .MaximumLength(150);

            RuleFor(x => x.DateOfBirth)
                .LessThan(DateOnly.FromDateTime(DateTime.UtcNow));

            RuleFor(x => x.NationalId)
                .NotEmpty()
                .MaximumLength(12);

            RuleFor(x => x.PhoneNumber)
                .NotEmpty()
                .MaximumLength(20);

            RuleFor(x => x.Email)
                .NotEmpty()
                .EmailAddress()
                .MaximumLength(150);

            RuleFor(x => x.Address)
                .NotEmpty()
                .MaximumLength(250);

            RuleFor(x => x.PositionId)
                .NotEmpty();

            RuleFor(x => x.HireDate)
                .LessThanOrEqualTo(
                    DateOnly.FromDateTime(DateTime.UtcNow));

            RuleFor(x => x.ProfessionalQualification)
                .MaximumLength(150);

            RuleFor(x => x.Major)
                .MaximumLength(150);
        }
    }
}
