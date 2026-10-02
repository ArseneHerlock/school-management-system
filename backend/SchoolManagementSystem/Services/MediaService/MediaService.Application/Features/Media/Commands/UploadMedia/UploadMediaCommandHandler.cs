using MediatR;
using MediaService.Application.DTOs;
using MediaService.Application.Interfaces;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace MediaService.Application.Features.Media.Commands.UploadMedia;

public class UploadMediaCommandHandler : IRequestHandler<UploadMediaCommand, MediaDto>
{
    private readonly IMediaDbContext _context;
    private readonly IFileStorageService _fileStorage;

    public UploadMediaCommandHandler(IMediaDbContext context, IFileStorageService fileStorage)
    {
        _context = context;
        _fileStorage = fileStorage;
    }

    public async Task<MediaDto> Handle(UploadMediaCommand request, CancellationToken cancellationToken)
    {
        var filePath = await _fileStorage.SaveFileAsync(request.File, cancellationToken);
        
        var media = new Domain.Entities.Media
        {
            FileName = request.File.FileName,
            FilePath = filePath,
            ContentType = request.File.ContentType,
            FileSize = request.File.Length,
            Extension = Path.GetExtension(request.File.FileName),
            UploadedAt = DateTime.UtcNow,
            UploadedBy = request.UploadedBy
        };

        _context.Medias.Add(media);
        await _context.SaveChangesAsync(cancellationToken);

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
