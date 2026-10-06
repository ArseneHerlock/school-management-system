using FluentValidation;

namespace NewsService.Application.Features.News.Queries.GetNewsList;

public sealed class GetNewsListQueryValidator : AbstractValidator<GetNewsListQuery>
{
    public GetNewsListQueryValidator()
    {
        RuleFor(x => x.Trang).InclusiveBetween(1, 1_000_000);
        RuleFor(x => x.SoLuongMoiTrang).InclusiveBetween(1, 100);
    }
}
