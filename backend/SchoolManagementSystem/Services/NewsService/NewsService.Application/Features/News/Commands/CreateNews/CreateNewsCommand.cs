using MediatR;
using NewsService.Application.DTOs;
using NewsService.Domain.Enums;

namespace NewsService.Application.Features.News.Commands.CreateNews;

public record CreateNewsCommand(
    string TieuDe,
    string? TomTat,
    string NoiDung,
    PhamViApDung PhamVi,
    Guid NhanSuId,
    bool XuatBanNgay = false
) : IRequest<TinTucDto>;
