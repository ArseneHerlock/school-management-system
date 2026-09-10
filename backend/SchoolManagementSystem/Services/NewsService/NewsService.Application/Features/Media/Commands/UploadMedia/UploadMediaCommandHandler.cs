using AutoMapper;
using MediatR;
using NewsService.Application.DTOs;
using NewsService.Application.Interfaces;
using NewsService.Domain.Interfaces.Repositories;
using MediaEntity = NewsService.Domain.Entities.Media;

namespace NewsService.Application.Features.Media.Commands.UploadMedia;

public class UploadMediaCommandHandler : IRequestHandler<UploadMediaCommand, MediaDto?>
{
    private readonly ITinTucRepository _tinTucRepository;
    private readonly IMediaRepository _mediaRepository;
    private readonly IFileStorageService _fileStorage;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UploadMediaCommandHandler(
        ITinTucRepository tinTucRepository,
        IMediaRepository mediaRepository,
        IFileStorageService fileStorage,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _tinTucRepository = tinTucRepository;
        _mediaRepository = mediaRepository;
        _fileStorage = fileStorage;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<MediaDto?> Handle(UploadMediaCommand request, CancellationToken cancellationToken)
    {
        var tinTucExists = await _tinTucRepository.TonTaiAsync(request.TinTucId, cancellationToken);
        if (!tinTucExists) return null;

        var duongDan = await _fileStorage.LuuFileAsync(
            request.FileStream, request.TenFile, request.KieuFile, cancellationToken);

        var media = MediaEntity.Tao(request.TinTucId, request.TenFile, duongDan, request.KieuFile, request.KichThuoc);

        await _mediaRepository.ThemAsync(media, cancellationToken);
        await _unitOfWork.LuuAsync(cancellationToken);

        return _mapper.Map<MediaDto>(media);
    }
}
