using MediatR;

namespace NewsService.Application.Features.News.Commands.DeleteNews;

public record DeleteNewsCommand(Guid Id) : IRequest<bool>;
