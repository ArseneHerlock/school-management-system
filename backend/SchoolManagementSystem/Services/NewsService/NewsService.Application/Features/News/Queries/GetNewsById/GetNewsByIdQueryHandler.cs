using AutoMapper;
using MediatR;
using NewsService.Application.DTOs;
using NewsService.Domain.Interfaces.Repositories;

namespace NewsService.Application.Features.News.Queries.GetNewsById;

public class GetNewsByIdQueryHandler : IRequestHandler<GetNewsByIdQuery, TinTucDto?>
{
    private readonly ITinTucRepository _repository;
    private readonly IMapper _mapper;

    public GetNewsByIdQueryHandler(ITinTucRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<TinTucDto?> Handle(GetNewsByIdQuery request, CancellationToken cancellationToken)
    {
        var tinTuc = await _repository.LayTheoIdAsync(request.Id, cancellationToken);
        return tinTuc is null ? null : _mapper.Map<TinTucDto>(tinTuc);
    }
}
