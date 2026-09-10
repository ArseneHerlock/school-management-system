using MediatR;

namespace NewsService.Application.Features.Media.Commands.DeleteMedia;

public record DeleteMediaCommand(Guid TinTucId, Guid MediaId) : IRequest<bool>;
