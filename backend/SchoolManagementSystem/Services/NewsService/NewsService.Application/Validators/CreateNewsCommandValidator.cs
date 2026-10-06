using FluentValidation;
using NewsService.Domain.Enums;

namespace NewsService.Application.Features.News.Commands.CreateNews;

public sealed class CreateNewsCommandValidator : AbstractValidator<CreateNewsCommand>
{
    public CreateNewsCommandValidator()
    {
        RuleFor(x => x.TieuDe)
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("Tieu de khong duoc de trong.")
            .MaximumLength(500).WithMessage("Tieu de khong duoc vuot qua 500 ky tu.");

        RuleFor(x => x.TomTat)
            .MaximumLength(1000).WithMessage("Tom tat khong duoc vuot qua 1000 ky tu.")
            .When(x => x.TomTat is not null);

        RuleFor(x => x.NoiDung)
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("Noi dung khong duoc de trong.")
            .MaximumLength(1_000_000)
            .WithMessage("Noi dung khong duoc vuot qua 1.000.000 ky tu.");

        RuleFor(x => x.NhanSuId)
            .NotEmpty().WithMessage("Nhan su ID khong hop le.");

        RuleFor(x => x.PhamVi)
            .IsInEnum().WithMessage("Pham vi ap dung khong hop le.");
    }
}
