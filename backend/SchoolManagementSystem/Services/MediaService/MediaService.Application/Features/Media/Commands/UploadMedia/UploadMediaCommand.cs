using MediatR;
using MediaService.Application.DTOs;
using Microsoft.AspNetCore.Http;
using System;

namespace MediaService.Application.Features.Media.Commands.UploadMedia;

public record UploadMediaCommand(IFormFile File, Guid UploadedBy) : IRequest<MediaDto>;
