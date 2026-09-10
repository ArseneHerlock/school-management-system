using MediatR;
using NewsService.Application.DTOs;

namespace NewsService.Application.Features.Media.Commands.UploadMedia;

public record UploadMediaCommand(
    Guid TinTucId,
    Stream FileStream,
    string TenFile,
    string KieuFile,
    long KichThuoc
) : IRequest<MediaDto?>;
