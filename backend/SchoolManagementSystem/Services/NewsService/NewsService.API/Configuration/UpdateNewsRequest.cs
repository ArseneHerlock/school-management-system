using NewsService.Domain.Enums;

namespace NewsService.API.Controllers.Requests;

/// <summary>Request body cho cap nhat tin tuc</summary>
public record UpdateNewsRequest(
    string TieuDe,
    string? TomTat,
    string NoiDung,
    PhamViApDung PhamVi,
    bool XuatBan = false
);
