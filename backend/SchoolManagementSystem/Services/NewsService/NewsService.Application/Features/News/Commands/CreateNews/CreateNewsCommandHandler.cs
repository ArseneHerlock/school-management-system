using AutoMapper;
using MediatR;
using NewsService.Application.DTOs;
using NewsService.Application.Interfaces;
using NewsService.Domain.Entities;
using NewsService.Domain.Interfaces.Repositories;

namespace NewsService.Application.Features.News.Commands.CreateNews;

public class CreateNewsCommandHandler : IRequestHandler<CreateNewsCommand, TinTucDto>
{
    private readonly ITinTucRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public CreateNewsCommandHandler(
        ITinTucRepository repository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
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

        return _mapper.Map<TinTucDto>(tinTuc);
    }
}
