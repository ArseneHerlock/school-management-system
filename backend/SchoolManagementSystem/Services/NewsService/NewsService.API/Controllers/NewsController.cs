using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewsService.API.Controllers.Requests;
using NewsService.Application.DTOs;
using NewsService.Application.Features.News.Commands.CreateNews;
using NewsService.Application.Features.News.Commands.DeleteNews;
using NewsService.Application.Features.News.Commands.UpdateNews;
using NewsService.Application.Features.News.Queries.GetNewsById;
using NewsService.Application.Features.News.Queries.GetNewsList;
using NewsService.Domain.Enums;
using System.Security.Claims;

namespace NewsService.API.Controllers;

[ApiController]
[Route("api/news")]
[Produces("application/json")]
public sealed class NewsController : ControllerBase
{
    private readonly IMediator _mediator;

    public NewsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<TinTucSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<TinTucSummaryDto>>> LayDanhSach(
        [FromQuery] int trang = 1,
        [FromQuery] int soLuongMoiTrang = 10,
        [FromQuery] TrangThaiTinTuc? trangThai = null,
        [FromQuery] PhamViApDung? phamVi = null,
        [FromQuery] string? search = null,
        [FromQuery] string? tuKhoa = null,
        CancellationToken ct = default)
    {
        if (trang is < 1 or > 1_000_000)
            return BadRequest(new { message = "Trang phai lon hon hoac bang 1." });

        if (soLuongMoiTrang is < 1 or > 100)
            return BadRequest(new { message = "SoLuongMoiTrang phai nam trong khoang 1-100." });

        var privileged = IsPrivilegedUser();

        if (!privileged)
        {
            // Public/normal users may only see published news.
            trangThai = TrangThaiTinTuc.DaXuatBan;
            phamVi = ResolveAudienceForCurrentUser();
        }

        var keyword = !string.IsNullOrWhiteSpace(search) ? search : tuKhoa;

        var result = await _mediator.Send(
            new GetNewsListQuery(trang, soLuongMoiTrang, trangThai, phamVi, keyword), ct);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TinTucDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TinTucDto>> LayTheoId(Guid id, CancellationToken ct = default)
    {
        var result = await _mediator.Send(new GetNewsByIdQuery(id), ct);
        if (result is null || result.TrangThai == TrangThaiTinTuc.DaXoa)
            return NotFound();

        if (!IsPrivilegedUser())
        {
            if (result.TrangThai != TrangThaiTinTuc.DaXuatBan)
                return NotFound();

            var audience = ResolveAudienceForCurrentUser();
            if (audience.HasValue &&
                result.PhamVi != PhamViApDung.TatCa &&
                result.PhamVi != audience.Value)
                return NotFound();
        }

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN,NHAN_SU")]
    [ProducesResponseType(typeof(TinTucDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TinTucDto>> Tao(
        [FromBody] CreateNewsRequest request, CancellationToken ct = default)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var nhanSuId))
            return Unauthorized(new { message = "JWT khong chua NameIdentifier hop le." });

        var command = new CreateNewsCommand(
            request.TieuDe,
            request.TomTat,
            request.NoiDung,
            request.PhamVi,
            nhanSuId,
            request.XuatBanNgay);

        var result = await _mediator.Send(command, ct);
        return CreatedAtAction(nameof(LayTheoId), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "ADMIN,NHAN_SU")]
    [ProducesResponseType(typeof(TinTucDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TinTucDto>> CapNhat(
        Guid id, [FromBody] UpdateNewsRequest request, CancellationToken ct = default)
    {
        var command = new UpdateNewsCommand(
            id, request.TieuDe, request.TomTat, request.NoiDung, request.PhamVi, request.XuatBan);

        var result = await _mediator.Send(command, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("{id:guid}/publish")]
    [Authorize(Roles = "ADMIN,NHAN_SU")]
    [ProducesResponseType(typeof(TinTucDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TinTucDto>> XuatBan(Guid id, CancellationToken ct = default)
    {
        var existing = await _mediator.Send(new GetNewsByIdQuery(id), ct);
        if (existing is null || existing.TrangThai == TrangThaiTinTuc.DaXoa)
            return NotFound();

        var command = new UpdateNewsCommand(
            id,
            existing.TieuDe,
            existing.TomTat,
            existing.NoiDung ?? string.Empty,
            existing.PhamVi,
            XuatBan: true);

        var result = await _mediator.Send(command, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Xoa(Guid id, CancellationToken ct = default)
    {
        var result = await _mediator.Send(new DeleteNewsCommand(id), ct);
        return result ? NoContent() : NotFound();
    }

    private bool IsPrivilegedUser() =>
        User.IsInRole("ADMIN") || User.IsInRole("NHAN_SU");

    private PhamViApDung? ResolveAudienceForCurrentUser()
    {
        if (User.IsInRole("PHU_HUYNH")) return PhamViApDung.PhuHuynh;
        if (User.IsInRole("GIAO_VIEN")) return PhamViApDung.GiaoVien;
        if (User.IsInRole("HOC_SINH")) return PhamViApDung.HocSinh;
        return null;
    }
}
