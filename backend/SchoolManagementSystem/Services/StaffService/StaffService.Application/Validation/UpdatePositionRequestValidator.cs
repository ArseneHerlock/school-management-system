using FluentValidation;
using StaffService.Application.DTOs.Position;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Application.Validation
{
    public class UpdatePositionRequestValidator
    : AbstractValidator<UpdatePositionRequest>
    {
        public UpdatePositionRequestValidator()
        {
            RuleFor(x => x.PositionCode)
                .NotEmpty()
                .MaximumLength(50);

            RuleFor(x => x.PositionName)
                .NotEmpty()
                .MaximumLength(150);

            RuleFor(x => x.Description)
                .MaximumLength(500);
        }
    }
}
