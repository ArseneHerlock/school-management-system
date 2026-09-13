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
public class NewsController : ControllerBase
{
    private readonly IMediator _mediator;

    public NewsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>Lay danh sach tin tuc (co phan trang va loc)</summary>
    /// <remarks>Nguoi dung chua dang nhap chi xem tin tuc Da Xuat Ban</remarks>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<TinTucSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<TinTucSummaryDto>>> LayDanhSach(
        [FromQuery] int trang = 1,
        [FromQuery] int soLuongMoiTrang = 10,
        [FromQuery] TrangThaiTinTuc? trangThai = null,
        [FromQuery] PhamViApDung? phamVi = null,
        CancellationToken ct = default)
    {
        // Nguoi dung chua dang nhap chi duoc xem tin da xuat ban
        if (!User.Identity!.IsAuthenticated)
            trangThai = TrangThaiTinTuc.DaXuatBan;

        var result = await _mediator.Send(
            new GetNewsListQuery(trang, soLuongMoiTrang, trangThai, phamVi), ct);
        return Ok(result);
    }

    /// <summary>Lay chi tiet mot tin tuc theo ID</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TinTucDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TinTucDto>> LayTheoId(Guid id, CancellationToken ct = default)
    {
        var result = await _mediator.Send(new GetNewsByIdQuery(id), ct);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Tao tin tuc moi (chi Nhan su / Admin)</summary>
    [HttpPost]
    [Authorize(Roles = "Administrator,NhanSu")]
    [ProducesResponseType(typeof(TinTucDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TinTucDto>> Tao(
        [FromBody] CreateNewsRequest request, CancellationToken ct = default)
    {
        var nhanSuId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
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

    /// <summary>Cap nhat tin tuc (chi Nhan su / Admin)</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Administrator,NhanSu")]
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

    /// <summary>Xoa mem tin tuc (chi Admin)</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Xoa(Guid id, CancellationToken ct = default)
    {
        var result = await _mediator.Send(new DeleteNewsCommand(id), ct);
        return result ? NoContent() : NotFound();
    }
}
