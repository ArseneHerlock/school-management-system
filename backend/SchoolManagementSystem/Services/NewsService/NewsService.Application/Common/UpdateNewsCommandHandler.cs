using AutoMapper;
using MediatR;
using NewsService.Application.DTOs;
using NewsService.Application.Interfaces;
using NewsService.Domain.Entities;
using NewsService.Domain.Enums;
using NewsService.Domain.Interfaces.Repositories;
using SchoolManagementSystem.BuildingBlocks.Caching;

namespace NewsService.Application.Features.News.Commands.UpdateNews;

public sealed class UpdateNewsCommandHandler : IRequestHandler<UpdateNewsCommand, TinTucDto?>
{
    private readonly ITinTucRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly INewsRealtimeNotifier _realtimeNotifier;
    private readonly INewsEventPublisher _eventPublisher;
    private readonly IRedisCacheService _cache;

    public UpdateNewsCommandHandler(
        ITinTucRepository repository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        INewsRealtimeNotifier realtimeNotifier,
        INewsEventPublisher eventPublisher,
        IRedisCacheService cache)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _realtimeNotifier = realtimeNotifier;
        _eventPublisher = eventPublisher;
        _cache = cache;
    }

    public async Task<TinTucDto?> Handle(UpdateNewsCommand request, CancellationToken cancellationToken)
    {
        var tinTuc = await _repository.LayTheoIdAsync(request.Id, cancellationToken);
        if (tinTuc is null || tinTuc.TrangThai == Domain.Enums.TrangThaiTinTuc.DaXoa)
            return null;

        tinTuc.CapNhat(request.TieuDe, request.TomTat, request.PhamVi);
        tinTuc.ChiTiet?.CapNhatNoiDung(request.NoiDung);

        var wasJustPublished = request.XuatBan && tinTuc.TrangThai != Domain.Enums.TrangThaiTinTuc.DaXuatBan;
        if (wasJustPublished)
            tinTuc.XuatBan();

        await _unitOfWork.LuuAsync(cancellationToken);

        await _cache.RemoveByPrefixAsync("sms:news:list:", cancellationToken);
        await _cache.RemoveAsync($"sms:news:detail:{request.Id}", cancellationToken);

        var result = _mapper.Map<TinTucDto>(tinTuc);

        _eventPublisher.Publish(new NewsEvent(
            result.Id,
            result.TieuDe,
            ToEventScope(result.PhamVi),
            result.NgayXuatBan ?? result.NgayCapNhat ?? result.NgayTao,
            wasJustPublished ? "PUBLISHED" : "UPDATED"));

        if (result.TrangThai == Domain.Enums.TrangThaiTinTuc.DaXuatBan)
            await _realtimeNotifier.NotifyUpdatedAsync(result, cancellationToken);

        return result;
    }


    private static string ToEventScope(PhamViApDung scope) => scope switch
    {
        PhamViApDung.TatCa => "TATCA",
        PhamViApDung.GiaoVien => "GIAOVIEN",
        PhamViApDung.PhuHuynh => "PHUHUYNH",
        PhamViApDung.HocSinh => "HOCSINH",
        _ => scope.ToString().ToUpperInvariant()
    };
}
