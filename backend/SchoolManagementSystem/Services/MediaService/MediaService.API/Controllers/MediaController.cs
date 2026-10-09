using MediatR;
using MediaService.Application.Features.Media.Commands.UploadMedia;
using MediaService.Application.Features.Media.Commands.DeleteMedia;
using MediaService.Application.Features.Media.Queries.GetMedia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System;
using System.Threading.Tasks;

namespace MediaService.API.Controllers;

[Route("api/media")]
[ApiController]
public class MediaController : ControllerBase
{
    private readonly IMediator _mediator;

    public MediaController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("upload")]
    [Authorize]
    public async Task<IActionResult> Upload([FromForm] IFormFile? file)
    {
        file ??= Request.Form.Files.FirstOrDefault();
        if (file == null || file.Length == 0) return BadRequest(new { message = "Không tìm thấy file tải lên." });

        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdString, out var uploadedBy))
        {
            uploadedBy = Guid.NewGuid();
        }

        try
        {
            var result = await _mediator.Send(new UploadMediaCommand(file, uploadedBy));
            return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
        }
        catch (Exception ex)
        {
            var msg = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = $"Lỗi upload media: {msg}" });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var result = await _mediator.Send(new GetMediaQuery(id));
        if (result == null) return NotFound();
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var success = await _mediator.Send(new DeleteMediaCommand(id));
        if (!success) return NotFound();
        return NoContent();
    }
}

