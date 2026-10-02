using FluentValidation;

namespace NewsService.Application.Features.News.Commands.CreateNews;

public class CreateNewsCommandValidator : AbstractValidator<CreateNewsCommand>
{
    public CreateNewsCommandValidator()
    {
        RuleFor(x => x.TieuDe)
            .NotEmpty().WithMessage("Tieu de khong duoc de trong.")
            .MaximumLength(500).WithMessage("Tieu de khong duoc vuot qua 500 ky tu.");

        RuleFor(x => x.NoiDung)
            .NotEmpty().WithMessage("Noi dung khong duoc de trong.");

        RuleFor(x => x.NhanSuId)
            .NotEmpty().WithMessage("Nhan su ID khong hop le.");
    }
}
