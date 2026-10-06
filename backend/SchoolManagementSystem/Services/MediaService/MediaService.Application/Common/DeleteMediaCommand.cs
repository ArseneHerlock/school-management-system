using MediatR;
using System;

namespace MediaService.Application.Features.Media.Commands.DeleteMedia;

public record DeleteMediaCommand(Guid Id) : IRequest<bool>;
