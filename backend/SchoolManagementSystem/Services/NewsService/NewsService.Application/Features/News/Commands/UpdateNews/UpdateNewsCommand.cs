using MediatR;
using NewsService.Application.DTOs;
using NewsService.Domain.Enums;

namespace NewsService.Application.Features.News.Commands.UpdateNews;

public record UpdateNewsCommand(
    Guid Id,
    string TieuDe,
    string? TomTat,
    string NoiDung,
    PhamViApDung PhamVi,
    bool XuatBan = false
) : IRequest<TinTucDto?>;
