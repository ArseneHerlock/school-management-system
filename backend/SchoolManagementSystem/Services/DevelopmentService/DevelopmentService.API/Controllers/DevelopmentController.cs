using DevelopmentService.Application.Abstractions;
using DevelopmentService.Application.DTOs;
using DevelopmentService.Infrastructure.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevelopmentService.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class DevelopmentController(IDevelopmentService service, RabbitMqEventBus eventBus) : ControllerBase
{
    // Domains
    [HttpGet("domains")]
    public async Task<IActionResult> Domains(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        var r = await service.GetAllDomainsAsync<object>(page, pageSize, search, ct);
        return Ok(new { r.Total, page, pageSize = r.Items.Count, items = r.Items });
    }

    [HttpGet("domains/{id:guid}")]
    public async Task<IActionResult> GetDomain(Guid id, CancellationToken ct)
    {
        var x = await service.GetDomainAsync(id, ct);
        return x is null ? NotFound(new { message = $"Không tìm thấy lĩnh vực phát triển với ID {id}" }) : Ok(x);
    }

    [HttpPost("domains")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> CreateDomain([FromBody] CreateDomainRequest r, CancellationToken ct)
    {
        try
        {
            var x = await service.CreateDomainAsync(r, ct);
            await eventBus.PublishAsync("development.domain.created", x, ct);
            return Created("", x);
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { error = e.Message });
        }
    }

    [HttpPut("domains/{id:guid}")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> UpdateDomain(Guid id, [FromBody] UpdateDomainRequest r, CancellationToken ct)
    {
        try
        {
            var updated = await service.UpdateDomainAsync(id, r, ct);
            if (!updated) return NotFound(new { message = $"Không tìm thấy lĩnh vực phát triển với ID {id}" });

            await eventBus.PublishAsync("development.domain.updated", new { id, r.Code, r.Name, OccurredAt = DateTime.UtcNow }, ct);
            return NoContent();
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { error = e.Message });
        }
    }

    [HttpDelete("domains/{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> DeleteDomain(Guid id, CancellationToken ct)
    {
        try
        {
            var deleted = await service.DeleteDomainAsync(id, ct);
            if (!deleted) return NotFound(new { message = $"Không tìm thấy lĩnh vực phát triển với ID {id}" });

            await eventBus.PublishAsync("development.domain.deleted", new { id, OccurredAt = DateTime.UtcNow }, ct);
            return NoContent();
        }
        catch (InvalidOperationException e)
        {
            return Conflict(new { error = e.Message });
        }
    }

    // Criteria
    [HttpGet("criteria")]
    public async Task<IActionResult> Criteria(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] Guid? domainId = null,
        [FromQuery] string? search = null,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default)
    {
        var r = await service.GetAllCriteriaAsync<object>(page, pageSize, domainId, search, includeInactive, ct);
        return Ok(new { r.Total, page, pageSize = r.Items.Count, items = r.Items });
    }

    [HttpGet("criteria/{id:guid}")]
    public async Task<IActionResult> GetCriterion(Guid id, CancellationToken ct)
    {
        var x = await service.GetCriterionAsync(id, ct);
        return x is null ? NotFound(new { message = $"Không tìm thấy tiêu chí với ID {id}" }) : Ok(x);
    }

    [HttpPost("criteria")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> CreateCriterion([FromBody] CreateCriterionRequest r, CancellationToken ct)
    {
        try
        {
            var x = await service.CreateCriterionAsync(r, ct);
            await eventBus.PublishAsync("development.criterion.created", x, ct);
            return Created("", x);
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { error = e.Message });
        }
    }

    [HttpPut("criteria/{id:guid}")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> UpdateCriterion(Guid id, [FromBody] UpdateCriterionRequest r, CancellationToken ct)
    {
        try
        {
            var updated = await service.UpdateCriterionAsync(id, r, ct);
            if (!updated) return NotFound(new { message = $"Không tìm thấy tiêu chí với ID {id}" });

            await eventBus.PublishAsync("development.criterion.updated", new { id, r.Code, r.Name, OccurredAt = DateTime.UtcNow }, ct);
            return NoContent();
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { error = e.Message });
        }
    }

    [HttpDelete("criteria/{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> DeleteCriterion(Guid id, CancellationToken ct)
    {
        try
        {
            var deleted = await service.DeleteCriterionAsync(id, ct);
            if (!deleted) return NotFound(new { message = $"Không tìm thấy tiêu chí với ID {id}" });

            await eventBus.PublishAsync("development.criterion.deleted", new { id, OccurredAt = DateTime.UtcNow }, ct);
            return NoContent();
        }
        catch (InvalidOperationException e)
        {
            return Conflict(new { error = e.Message });
        }
    }

    // Assessments
    [HttpGet("assessments")]
    public async Task<IActionResult> Assessments(
        [FromQuery] Guid? childId = null,
        [FromQuery] Guid? criterionId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var r = await service.GetAssessmentsAsync<object>(childId, criterionId, page, pageSize, ct);
        return Ok(new { r.Total, page, pageSize = r.Items.Count, items = r.Items });
    }

    [HttpGet("assessments/{id:guid}")]
    public async Task<IActionResult> GetAssessment(Guid id, CancellationToken ct)
    {
        var x = await service.GetAssessmentAsync(id, ct);
        return x is null ? NotFound(new { message = $"Không tìm thấy đánh giá với ID {id}" }) : Ok(x);
    }

    [HttpPost("assessments")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> CreateAssessment([FromBody] CreateAssessmentRequest r, CancellationToken ct)
    {
        try
        {
            var x = await service.CreateAssessmentAsync(r, ct);
            await eventBus.PublishAsync("development.assessment.created", x, ct);
            return Created("", x);
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { error = e.Message });
        }
    }

    [HttpPut("assessments/{id:guid}")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> UpdateAssessment(Guid id, [FromBody] UpdateAssessmentRequest r, CancellationToken ct)
    {
        var updated = await service.UpdateAssessmentAsync(id, r, ct);
        if (!updated) return NotFound(new { message = $"Không tìm thấy đánh giá với ID {id}" });

        await eventBus.PublishAsync("development.assessment.updated", new { id, OccurredAt = DateTime.UtcNow }, ct);
        return NoContent();
    }

    [HttpDelete("assessments/{id:guid}")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> DeleteAssessment(Guid id, CancellationToken ct)
    {
        var deleted = await service.DeleteAssessmentAsync(id, ct);
        if (!deleted) return NotFound(new { message = $"Không tìm thấy đánh giá với ID {id}" });

        await eventBus.PublishAsync("development.assessment.deleted", new { id, OccurredAt = DateTime.UtcNow }, ct);
        return NoContent();
    }

    [HttpGet("children/{childId:guid}/assessment-history")]
    public async Task<IActionResult> ChildHistory(Guid childId, [FromQuery] Guid? criterionId = null, CancellationToken ct = default)
    {
        return Ok(await service.GetChildHistoryAsync(childId, criterionId, ct));
    }
}
