using FluentValidation;

namespace NewsService.Application.Features.News.Commands.UpdateNews;

public class UpdateNewsCommandValidator : AbstractValidator<UpdateNewsCommand>
{
    public UpdateNewsCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.TieuDe).NotEmpty().MaximumLength(500);
        RuleFor(x => x.NoiDung).NotEmpty();
    }
}
