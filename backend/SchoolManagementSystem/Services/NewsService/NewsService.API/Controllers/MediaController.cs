using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewsService.Application.DTOs;
using NewsService.Application.Features.Media.Commands.DeleteMedia;
using NewsService.Application.Features.Media.Commands.UploadMedia;

namespace NewsService.API.Controllers;

[ApiController]
[Route("api/news/{tinTucId:guid}/media")]
[Authorize(Roles = "Admin,NhanSu")]
[Produces("application/json")]
public class MediaController : ControllerBase
{
    private readonly IMediator _mediator;

    public MediaController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>Upload file dinh kem cho tin tuc (toi da 50MB)</summary>
    [HttpPost]
    [RequestSizeLimit(50 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 50 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(MediaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MediaDto>> Upload(
        Guid tinTucId,
        IFormFile file,
        CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "File khong hop le hoac rong." });

        var command = new UploadMediaCommand(
            tinTucId,
            file.OpenReadStream(),
            file.FileName,
            file.ContentType,
            file.Length);

        var result = await _mediator.Send(command, ct);
        return result is null
            ? NotFound(new { message = "Tin tuc khong ton tai." })
            : Ok(result);
    }

    /// <summary>Xoa file dinh kem</summary>
    [HttpDelete("{mediaId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Xoa(Guid tinTucId, Guid mediaId, CancellationToken ct = default)
    {
        var result = await _mediator.Send(new DeleteMediaCommand(tinTucId, mediaId), ct);
        return result ? NoContent() : NotFound();
    }
}
