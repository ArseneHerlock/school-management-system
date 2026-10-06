using MediatR;
using NewsService.Application.Interfaces;
using NewsService.Domain.Enums;
using NewsService.Domain.Interfaces.Repositories;

namespace NewsService.Application.Features.News.Commands.DeleteNews;

public sealed class DeleteNewsCommandHandler : IRequestHandler<DeleteNewsCommand, bool>
{
    private readonly ITinTucRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INewsRealtimeNotifier _realtimeNotifier;
    private readonly INewsEventPublisher _eventPublisher;

    public DeleteNewsCommandHandler(
        ITinTucRepository repository,
        IUnitOfWork unitOfWork,
        INewsRealtimeNotifier realtimeNotifier,
        INewsEventPublisher eventPublisher)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _realtimeNotifier = realtimeNotifier;
        _eventPublisher = eventPublisher;
    }

    public async Task<bool> Handle(DeleteNewsCommand request, CancellationToken cancellationToken)
    {
        var tinTuc = await _repository.LayTheoIdAsync(request.Id, cancellationToken);
        if (tinTuc is null || tinTuc.TrangThai == TrangThaiTinTuc.DaXoa)
            return false;

        var wasPublished = tinTuc.TrangThai == TrangThaiTinTuc.DaXuatBan;
        var phamVi = tinTuc.PhamVi;
        var title = tinTuc.TieuDe;

        tinTuc.Xoa();
        await _unitOfWork.LuuAsync(cancellationToken);

        _eventPublisher.Publish(new NewsEvent(
            request.Id,
            title,
            ToEventScope(phamVi),
            DateTime.UtcNow,
            "DELETED"));

        if (wasPublished)
            await _realtimeNotifier.NotifyDeletedAsync(request.Id, phamVi, cancellationToken);

        return true;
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
