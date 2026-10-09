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
        
        var fileName = Path.GetFileName(request.File.FileName);
        if (fileName.Length > 240) fileName = fileName.Substring(0, 240);

        var contentType = request.File.ContentType ?? "application/octet-stream";
        if (contentType.Length > 90) contentType = contentType.Substring(0, 90);

        var ext = Path.GetExtension(fileName);
        if (ext.Length > 20) ext = ext.Substring(0, 20);

        var media = new Domain.Entities.Media
        {
            FileName = fileName,
            FilePath = filePath,
            ContentType = contentType,
            FileSize = request.File.Length,
            Extension = ext,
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
