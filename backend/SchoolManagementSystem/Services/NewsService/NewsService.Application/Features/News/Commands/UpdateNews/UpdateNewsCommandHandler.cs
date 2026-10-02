using AutoMapper;
using MediatR;
using NewsService.Application.DTOs;
using NewsService.Application.Interfaces;
using NewsService.Domain.Interfaces.Repositories;

namespace NewsService.Application.Features.News.Commands.UpdateNews;

public class UpdateNewsCommandHandler : IRequestHandler<UpdateNewsCommand, TinTucDto?>
{
    private readonly ITinTucRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UpdateNewsCommandHandler(
        ITinTucRepository repository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<TinTucDto?> Handle(UpdateNewsCommand request, CancellationToken cancellationToken)
    {
        var tinTuc = await _repository.LayTheoIdAsync(request.Id, cancellationToken);
        if (tinTuc is null) return null;

        tinTuc.CapNhat(request.TieuDe, request.TomTat, request.PhamVi);
        tinTuc.ChiTiet?.CapNhatNoiDung(request.NoiDung);

        if (request.XuatBan && tinTuc.TrangThai != Domain.Enums.TrangThaiTinTuc.DaXuatBan)
            tinTuc.XuatBan();

        await _unitOfWork.LuuAsync(cancellationToken);
        return _mapper.Map<TinTucDto>(tinTuc);
    }
}
