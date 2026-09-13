using MediatR;
using MediaService.Application.DTOs;
using MediaService.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace MediaService.Application.Features.Media.Queries.GetMedia;

public class GetMediaQueryHandler : IRequestHandler<GetMediaQuery, MediaDto?>
{
    private readonly IMediaDbContext _context;

    public GetMediaQueryHandler(IMediaDbContext context)
    {
        _context = context;
    }

    public async Task<MediaDto?> Handle(GetMediaQuery request, CancellationToken cancellationToken)
    {
        var media = await _context.Medias.FirstOrDefaultAsync(m => m.Id == request.Id, cancellationToken);
        if (media == null) return null;

        return new MediaDto
        {
            Id = media.Id,
            FileName = media.FileName,
            FilePath = media.FilePath,
            FileUrl = "/uploads/" + media.FilePath,
            ContentType = media.ContentType,
            FileSize = media.FileSize,
            UploadedAt = media.UploadedAt
        };
    }
}
