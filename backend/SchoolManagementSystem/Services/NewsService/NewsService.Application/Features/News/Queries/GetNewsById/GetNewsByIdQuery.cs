using MediatR;
using NewsService.Application.DTOs;

namespace NewsService.Application.Features.News.Queries.GetNewsById;

public record GetNewsByIdQuery(Guid Id) : IRequest<TinTucDto?>;
