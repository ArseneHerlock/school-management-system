using MediatR;
using MediaService.Application.Features.Media.Commands.UploadMedia;
using MediaService.Application.Features.Media.Commands.DeleteMedia;
using MediaService.Application.Features.Media.Queries.GetMedia;
using MediaService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Messaging;
using System.Security.Claims;
using System;
using System.IO;
using System.Threading.Tasks;

namespace MediaService.API.Controllers;

[Route("api/media")]
[ApiController]
public class MediaController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IRabbitMqEventPublisher _eventPublisher;

    public MediaController(IMediator mediator, IRabbitMqEventPublisher eventPublisher)
    {
        _mediator = mediator;
        _eventPublisher = eventPublisher;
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

            await _eventPublisher.PublishAsync("media.uploaded", new
            {
                id = result.Id,
                fileName = result.FileName,
                filePath = result.FilePath,
                fileUrl = result.FileUrl,
                contentType = result.ContentType,
                fileSize = result.FileSize,
                uploadedAt = result.UploadedAt
            });

            return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
        }
        catch (Exception ex)
        {
            var msg = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = $"Lỗi upload media: {msg}" });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, [FromServices] IFileStorageService fileStorage)
    {
        var accept = Request.Headers.Accept.ToString();
        var forceFile = Request.Query.ContainsKey("file") || accept.StartsWith("image/", StringComparison.OrdinalIgnoreCase);
        if (forceFile)
        {
            return await GetFile(id, fileStorage);
        }
        var result = await _mediator.Send(new GetMediaQuery(id));
        if (result == null) return NotFound();
        return Ok(result);
    }

    [HttpGet("{id:guid}/file")]
    public async Task<IActionResult> GetFile(Guid id, [FromServices] IFileStorageService fileStorage)
    {
        var media = await _mediator.Send(new GetMediaQuery(id));
        if (media == null) return NotFound(new { message = "Media không tồn tại." });

        var fullPath = fileStorage.GetFileFullPath(media.FilePath);
        if (fullPath == null || !System.IO.File.Exists(fullPath))
            return NotFound(new { message = "File không tồn tại trên hệ thống lưu trữ." });

        var contentType = !string.IsNullOrWhiteSpace(media.ContentType) ? media.ContentType : "application/octet-stream";
        var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return File(stream, contentType, media.FileName, enableRangeProcessing: true);
    }

    [HttpGet("{id:guid}/download")]
    public Task<IActionResult> DownloadFile(Guid id, [FromServices] IFileStorageService fileStorage) => GetFile(id, fileStorage);

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var success = await _mediator.Send(new DeleteMediaCommand(id));
        if (!success) return NotFound();

        await _eventPublisher.PublishAsync("media.deleted", new { id });

        return NoContent();
    }
}
