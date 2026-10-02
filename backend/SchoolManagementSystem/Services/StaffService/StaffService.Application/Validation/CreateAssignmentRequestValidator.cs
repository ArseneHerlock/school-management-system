using FluentValidation;
using StaffService.Application.DTOs.Assignment;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Application.Validation
{
    public class CreateAssignmentRequestValidator
    : AbstractValidator<CreateAssignmentRequest>
    {
        public CreateAssignmentRequestValidator()
        {
            RuleFor(x => x.StaffId)
                .NotEmpty();

            RuleFor(x => x.ClassId)
                .NotEmpty();

            RuleFor(x => x)
                .Must(x =>
                    !x.EndDate.HasValue ||
                    x.EndDate.Value >= x.StartDate)
                .WithMessage(
                    "EndDate cannot be earlier than StartDate.");
        }
    }
}
