using NewsService.Domain.Enums;

namespace NewsService.API.Controllers.Requests;

/// <summary>Request body cho tao tin tuc moi</summary>
public record CreateNewsRequest(
    string TieuDe,
    string? TomTat,
    string NoiDung,
    PhamViApDung PhamVi,
    bool XuatBanNgay = false
);
