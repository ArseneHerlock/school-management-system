using ActivityService.Application.Abstractions;
using ActivityService.Application.DTOs;
using ActivityService.Infrastructure.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ActivityService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/activities")]
public sealed class ActivitiesController(IActivityService service, RabbitMqEventBus eventBus) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default)
    {
        var (items, total) = await service.GetAllAsync(page, pageSize, search, includeInactive, ct);
        return Ok(new { total, page, pageSize = items.Count, items });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await service.GetByIdAsync(id, ct);
        return result is null ? NotFound(new { message = $"Không tìm thấy hoạt động với ID {id}" }) : Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> Create([FromBody] CreateActivityRequest request, CancellationToken ct)
    {
        try
        {
            var created = await service.CreateAsync(request, ct);
            await eventBus.PublishAsync("activity.created", new { created.Id, created.Code, created.Name, OccurredAt = DateTime.UtcNow }, ct);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateActivityRequest request, CancellationToken ct)
    {
        try
        {
            var updated = await service.UpdateAsync(id, request, ct);
            if (!updated) return NotFound(new { message = $"Không tìm thấy hoạt động với ID {id}" });

            await eventBus.PublishAsync("activity.updated", new { id, request.Code, request.Name, OccurredAt = DateTime.UtcNow }, ct);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await service.DeleteAsync(id, ct);
        if (!deleted) return NotFound(new { message = $"Không tìm thấy hoạt động với ID {id}" });

        await eventBus.PublishAsync("activity.deleted", new { id, OccurredAt = DateTime.UtcNow }, ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/active")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> SetActive(Guid id, [FromBody] bool isActive, CancellationToken ct)
    {
        var updated = await service.SetActiveAsync(id, isActive, ct);
        if (!updated) return NotFound(new { message = $"Không tìm thấy hoạt động với ID {id}" });

        await eventBus.PublishAsync("activity.status-changed", new { id, isActive, OccurredAt = DateTime.UtcNow }, ct);
        return NoContent();
    }

    [HttpPut("{id:guid}/criteria")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> LinkCriterion(Guid id, [FromBody] LinkCriterionRequest request, CancellationToken ct)
    {
        var linked = await service.LinkCriterionAsync(id, request, ct);
        if (!linked) return NotFound(new { message = $"Không tìm thấy hoạt động với ID {id}" });

        await eventBus.PublishAsync("activity.criterion-linked", new { activityId = id, request.DevelopmentCriterionId, OccurredAt = DateTime.UtcNow }, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}/criteria/{criterionId:guid}")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> UnlinkCriterion(Guid id, Guid criterionId, CancellationToken ct)
    {
        var unlinked = await service.UnlinkCriterionAsync(id, criterionId, ct);
        if (!unlinked) return NotFound(new { message = $"Không tìm thấy liên kết tiêu chí hoặc hoạt động" });

        await eventBus.PublishAsync("activity.criterion-unlinked", new { activityId = id, developmentCriterionId = criterionId, OccurredAt = DateTime.UtcNow }, ct);
        return NoContent();
    }
}
