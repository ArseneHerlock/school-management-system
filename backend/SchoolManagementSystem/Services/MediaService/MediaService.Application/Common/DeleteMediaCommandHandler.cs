using MediatR;
using MediaService.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace MediaService.Application.Features.Media.Commands.DeleteMedia;

public class DeleteMediaCommandHandler : IRequestHandler<DeleteMediaCommand, bool>
{
    private readonly IMediaDbContext _context;
    private readonly IFileStorageService _fileStorage;

    public DeleteMediaCommandHandler(IMediaDbContext context, IFileStorageService fileStorage)
    {
        _context = context;
        _fileStorage = fileStorage;
    }

    public async Task<bool> Handle(DeleteMediaCommand request, CancellationToken cancellationToken)
    {
        var media = await _context.Medias.FirstOrDefaultAsync(m => m.Id == request.Id, cancellationToken);
        if (media == null) return false;

        _fileStorage.DeleteFile(media.FilePath);
        _context.Medias.Remove(media);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
