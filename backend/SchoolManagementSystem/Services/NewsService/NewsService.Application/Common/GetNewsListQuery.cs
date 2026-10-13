using MediatR;
using NewsService.Application.DTOs;
using NewsService.Domain.Enums;

namespace NewsService.Application.Features.News.Queries.GetNewsList;

public record GetNewsListQuery(
    int Trang = 1,
    int SoLuongMoiTrang = 10,
    TrangThaiTinTuc? TrangThai = null,
    PhamViApDung? PhamVi = null,
    string? TuKhoa = null
) : IRequest<PagedResult<TinTucSummaryDto>>;
