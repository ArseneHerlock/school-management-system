using AutoMapper;
using MediatR;
using NewsService.Application.DTOs;
using NewsService.Domain.Interfaces.Repositories;
using SchoolManagementSystem.BuildingBlocks.Caching;

namespace NewsService.Application.Features.News.Queries.GetNewsList;

public class GetNewsListQueryHandler : IRequestHandler<GetNewsListQuery, PagedResult<TinTucSummaryDto>>
{
    private readonly ITinTucRepository _repository;
    private readonly IMapper _mapper;
    private readonly IRedisCacheService _cache;

    public GetNewsListQueryHandler(ITinTucRepository repository, IMapper mapper, IRedisCacheService cache)
    {
        _repository = repository;
        _mapper = mapper;
        _cache = cache;
    }

    public async Task<PagedResult<TinTucSummaryDto>> Handle(
        GetNewsListQuery request, CancellationToken cancellationToken)
    {
        var cacheKey = $"sms:news:list:p{request.Trang}_s{request.SoLuongMoiTrang}_st{request.TrangThai}_aud{request.PhamVi}_q{request.TuKhoa}";

        return await _cache.GetOrCreateAsync(
            cacheKey,
            async ct =>
            {
                var (items, total) = await _repository.LayDanhSachAsync(
                    request.Trang,
                    request.SoLuongMoiTrang,
                    request.TrangThai,
                    request.PhamVi,
                    request.TuKhoa,
                    ct);

                var dtos = _mapper.Map<IReadOnlyList<TinTucSummaryDto>>(items);
                return PagedResult<TinTucSummaryDto>.Tao(dtos, total, request.Trang, request.SoLuongMoiTrang);
            },
            TimeSpan.FromMinutes(5),
            cancellationToken);
    }
}
