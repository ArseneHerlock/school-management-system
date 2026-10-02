using MediatR;
using MediaService.Application.DTOs;
using System;

namespace MediaService.Application.Features.Media.Queries.GetMedia;

public record GetMediaQuery(Guid Id) : IRequest<MediaDto?>;
