using FluentValidation;
using NewsService.Domain.Enums;

namespace NewsService.Application.Features.News.Commands.UpdateNews;

public sealed class UpdateNewsCommandValidator : AbstractValidator<UpdateNewsCommand>
{
    public UpdateNewsCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.TieuDe).Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage("Tieu de khong duoc de trong.").MaximumLength(500);
        RuleFor(x => x.TomTat)
            .MaximumLength(1000)
            .When(x => x.TomTat is not null);
        RuleFor(x => x.NoiDung)
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("Noi dung khong duoc de trong.")
            .MaximumLength(1_000_000)
            .WithMessage("Noi dung khong duoc vuot qua 1.000.000 ky tu.");
        RuleFor(x => x.PhamVi).IsInEnum();
    }
}
