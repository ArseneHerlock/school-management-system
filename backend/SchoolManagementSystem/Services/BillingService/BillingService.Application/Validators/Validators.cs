using BillingService.Application.DTOs;
using FluentValidation;
namespace BillingService.Application.Validators;
public sealed class CreateFeeValidator : AbstractValidator<CreateFeeRequest>
{
    public CreateFeeValidator(){RuleFor(x=>x.Name).NotEmpty().MaximumLength(200);RuleFor(x=>x.Amount).GreaterThanOrEqualTo(0);RuleFor(x=>x.Unit).NotEmpty().MaximumLength(50);RuleFor(x=>x.SchoolYear).NotEmpty().MaximumLength(20);}
}
public sealed class CreateBillingValidator : AbstractValidator<CreateBillingRequest>
{
    public CreateBillingValidator(){RuleFor(x=>x.ChildId).NotEmpty();RuleFor(x=>x.PayerId).NotEmpty();RuleFor(x=>x.BillingPeriod).NotEmpty().MaximumLength(30);RuleFor(x=>x.SchoolYear).NotEmpty();}
}
public sealed class CreatePaymentValidator : AbstractValidator<CreatePaymentRequest>
{
    public CreatePaymentValidator(){RuleFor(x=>x.InvoiceId).NotEmpty();RuleFor(x=>x.Amount).GreaterThan(0);RuleFor(x=>x.IdempotencyKey).NotEmpty().MaximumLength(100);}
}
public sealed class CreateRefundValidator : AbstractValidator<CreateRefundRequest>
{
    public CreateRefundValidator(){RuleFor(x=>x.PaymentId).NotEmpty();RuleFor(x=>x.Amount).GreaterThan(0);RuleFor(x=>x.Reason).NotEmpty().MaximumLength(1000);}
}
