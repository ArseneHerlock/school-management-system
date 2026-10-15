using AutoMapper;
using MediatR;
using NewsService.Application.DTOs;
using NewsService.Domain.Interfaces.Repositories;
using SchoolManagementSystem.BuildingBlocks.Caching;

namespace NewsService.Application.Features.News.Queries.GetNewsById;

public class GetNewsByIdQueryHandler : IRequestHandler<GetNewsByIdQuery, TinTucDto?>
{
    private readonly ITinTucRepository _repository;
    private readonly IMapper _mapper;
    private readonly IRedisCacheService _cache;

    public GetNewsByIdQueryHandler(ITinTucRepository repository, IMapper mapper, IRedisCacheService cache)
    {
        _repository = repository;
        _mapper = mapper;
        _cache = cache;
    }

    public async Task<TinTucDto?> Handle(GetNewsByIdQuery request, CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync(
            $"sms:news:detail:{request.Id}",
            async ct =>
            {
                var tinTuc = await _repository.LayTheoIdAsync(request.Id, ct);
                return tinTuc is null ? null : _mapper.Map<TinTucDto>(tinTuc);
            },
            TimeSpan.FromMinutes(10),
            cancellationToken);
    }
}
