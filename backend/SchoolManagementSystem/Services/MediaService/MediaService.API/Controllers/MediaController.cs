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
    [Authorize] // Có thể thêm Roles = "ADMIN,NhanSu" nếu cần
    public async Task<IActionResult> Upload([FromForm] IFormFile file)
    {
        if (file == null || file.Length == 0) return BadRequest("No file provided.");

        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdString, out var uploadedBy))
        {
            return Unauthorized("User ID not found in token.");
        }

        var result = await _mediator.Send(new UploadMediaCommand(file, uploadedBy));
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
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

