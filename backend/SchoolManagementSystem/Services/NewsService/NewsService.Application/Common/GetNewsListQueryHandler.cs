using AutoMapper;
using MediatR;
using NewsService.Application.DTOs;
using NewsService.Domain.Interfaces.Repositories;

namespace NewsService.Application.Features.News.Queries.GetNewsList;

public class GetNewsListQueryHandler : IRequestHandler<GetNewsListQuery, PagedResult<TinTucSummaryDto>>
{
    private readonly ITinTucRepository _repository;
    private readonly IMapper _mapper;

    public GetNewsListQueryHandler(ITinTucRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<PagedResult<TinTucSummaryDto>> Handle(
        GetNewsListQuery request, CancellationToken cancellationToken)
    {
        var (items, total) = await _repository.LayDanhSachAsync(
            request.Trang,
            request.SoLuongMoiTrang,
            request.TrangThai,
            request.PhamVi,
            request.TuKhoa,
            cancellationToken);

        var dtos = _mapper.Map<IReadOnlyList<TinTucSummaryDto>>(items);
        return PagedResult<TinTucSummaryDto>.Tao(dtos, total, request.Trang, request.SoLuongMoiTrang);
    }
}
