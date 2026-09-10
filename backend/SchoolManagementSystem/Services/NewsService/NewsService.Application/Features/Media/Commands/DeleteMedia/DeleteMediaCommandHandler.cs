using MediatR;
using NewsService.Application.Interfaces;
using NewsService.Domain.Interfaces.Repositories;

namespace NewsService.Application.Features.Media.Commands.DeleteMedia;

public class DeleteMediaCommandHandler : IRequestHandler<DeleteMediaCommand, bool>
{
    private readonly IMediaRepository _mediaRepository;
    private readonly IFileStorageService _fileStorage;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteMediaCommandHandler(
        IMediaRepository mediaRepository,
        IFileStorageService fileStorage,
        IUnitOfWork unitOfWork)
    {
        _mediaRepository = mediaRepository;
        _fileStorage = fileStorage;
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteMediaCommand request, CancellationToken cancellationToken)
    {
        var media = await _mediaRepository.LayTheoIdAsync(request.MediaId, cancellationToken);
        if (media is null || media.TinTucId != request.TinTucId) return false;

        await _fileStorage.XoaFileAsync(media.DuongDan, cancellationToken);
        await _mediaRepository.XoaAsync(media, cancellationToken);
        await _unitOfWork.LuuAsync(cancellationToken);
        return true;
    }
}
