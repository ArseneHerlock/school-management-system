using AutoMapper;
using MediatR;
using NewsService.Application.DTOs;
using NewsService.Application.Interfaces;
using NewsService.Domain.Entities;
using NewsService.Domain.Enums;
using NewsService.Domain.Interfaces.Repositories;
using SchoolManagementSystem.BuildingBlocks.Caching;

namespace NewsService.Application.Features.News.Commands.CreateNews;

public sealed class CreateNewsCommandHandler : IRequestHandler<CreateNewsCommand, TinTucDto>
{
    private readonly ITinTucRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly INewsRealtimeNotifier _realtimeNotifier;
    private readonly INewsEventPublisher _eventPublisher;
    private readonly IRedisCacheService _cache;

    public CreateNewsCommandHandler(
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

    public async Task<TinTucDto> Handle(CreateNewsCommand request, CancellationToken cancellationToken)
    {
        var tinTuc = TinTuc.Tao(request.TieuDe, request.TomTat, request.PhamVi, request.NhanSuId);
        var chiTiet = ChiTietTinTuc.Tao(tinTuc.Id, request.NoiDung);
        tinTuc.DatChiTiet(chiTiet);

        if (request.XuatBanNgay)
            tinTuc.XuatBan();

        await _repository.ThemAsync(tinTuc, cancellationToken);
        await _unitOfWork.LuuAsync(cancellationToken);

        await _cache.RemoveByPrefixAsync("sms:news:list:", cancellationToken);

        var result = _mapper.Map<TinTucDto>(tinTuc);

        _eventPublisher.Publish(new NewsEvent(
            result.Id,
            result.TieuDe,
            ToEventScope(result.PhamVi),
            result.NgayXuatBan ?? result.NgayTao,
            "CREATED"));

        if (result.TrangThai == Domain.Enums.TrangThaiTinTuc.DaXuatBan)
        {
            _eventPublisher.Publish(new NewsEvent(
                result.Id,
                result.TieuDe,
                ToEventScope(result.PhamVi),
                result.NgayXuatBan ?? result.NgayTao,
                "PUBLISHED"));

            await _realtimeNotifier.NotifyCreatedAsync(result, cancellationToken);
        }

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
