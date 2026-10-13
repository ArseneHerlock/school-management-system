using System.Security.Claims;
using AssessmentService.Application.DTOs;
using AssessmentService.Domain.Entities;
using AssessmentService.Infrastructure.Messaging;
using AssessmentService.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssessmentService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/assessments")]
public sealed class AssessmentController : ControllerBase
{
    private readonly AssessmentDbContext _db;
    private readonly RabbitMqPublisher _events;

    public AssessmentController(AssessmentDbContext db, RabbitMqPublisher events)
    {
        _db = db;
        _events = events;
    }

    [HttpGet("criteria")]
    public async Task<IActionResult> Criteria(CancellationToken ct)
    {
        var criteria = await _db.Criteria
            .AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .Select(x => new CriterionDto(x.Id, x.Category, x.Name, x.SortOrder))
            .ToListAsync(ct);

        return Ok(criteria);
    }

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] string? childId,
        [FromQuery] DateOnly? date,
        [FromQuery] int? minScore,
        CancellationToken ct)
    {
        var query = _db.Assessments.AsNoTracking().AsQueryable();

        if (!User.IsInRole("ADMIN") && User.IsInRole("PHU_HUYNH"))
        {
            if (!string.IsNullOrWhiteSpace(childId))
            {
                query = query.Where(x => x.ChildId == childId);
            }
            else
            {
                return Ok(Array.Empty<AssessmentResponse>());
            }
        }
        else if (!string.IsNullOrWhiteSpace(childId))
        {
            query = query.Where(x => x.ChildId == childId);
        }

        if (date.HasValue)
        {
            query = query.Where(x => x.Date == date.Value);
        }

        if (minScore.HasValue)
        {
            query = query.Where(x => x.Score >= minScore.Value);
        }

        var results = await query
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.CreatedAtUtc)
            .Select(x => new AssessmentResponse(
                x.Id,
                x.ChildId,
                x.TeacherUserId,
                x.Date,
                x.CriterionId,
                x.Score,
                x.Note,
                x.CreatedAtUtc))
            .ToListAsync(ct);

        return Ok(results);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var assessment = await _db.Assessments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (assessment is null)
        {
            return NotFound(new { message = "Đánh giá không tồn tại." });
        }

        return Ok(new AssessmentResponse(
            assessment.Id,
            assessment.ChildId,
            assessment.TeacherUserId,
            assessment.Date,
            assessment.CriterionId,
            assessment.Score,
            assessment.Note,
            assessment.CreatedAtUtc));
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> Create([FromBody] CreateAssessmentRequest r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.ChildId))
        {
            return BadRequest(new { message = "Mã học sinh là bắt buộc." });
        }

        if (r.Score < 1 || r.Score > 5)
        {
            return BadRequest(new { message = "Mức đánh giá phải từ 1 đến 5." });
        }

        if (string.IsNullOrWhiteSpace(r.CriterionId) || !await _db.Criteria.AnyAsync(x => x.Id == r.CriterionId, ct))
        {
            return BadRequest(new { message = "Tiêu chí không tồn tại." });
        }

        var teacherClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub")?.Value;
        if (!Guid.TryParse(teacherClaim, out var teacher))
        {
            return Unauthorized();
        }

        var assessment = new Assessment
        {
            Id = Guid.NewGuid(),
            ChildId = r.ChildId.Trim(),
            TeacherUserId = teacher,
            Date = r.Date,
            CriterionId = r.CriterionId.Trim(),
            Score = r.Score,
            Note = r.Note?.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Assessments.Add(assessment);
        await _db.SaveChangesAsync(ct);

        await _events.PublishAsync("assessment.created", assessment, ct);

        var response = new AssessmentResponse(
            assessment.Id,
            assessment.ChildId,
            assessment.TeacherUserId,
            assessment.Date,
            assessment.CriterionId,
            assessment.Score,
            assessment.Note,
            assessment.CreatedAtUtc);

        return CreatedAtAction(nameof(GetById), new { id = assessment.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAssessmentRequest r, CancellationToken ct)
    {
        var assessment = await _db.Assessments.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (assessment is null)
        {
            return NotFound(new { message = "Đánh giá không tồn tại." });
        }

        if (r.Score < 1 || r.Score > 5)
        {
            return BadRequest(new { message = "Mức đánh giá phải từ 1 đến 5." });
        }

        if (string.IsNullOrWhiteSpace(r.CriterionId) || !await _db.Criteria.AnyAsync(x => x.Id == r.CriterionId, ct))
        {
            return BadRequest(new { message = "Tiêu chí không tồn tại." });
        }

        assessment.Date = r.Date;
        assessment.CriterionId = r.CriterionId.Trim();
        assessment.Score = r.Score;
        assessment.Note = r.Note?.Trim();

        await _db.SaveChangesAsync(ct);

        await _events.PublishAsync("assessment.updated", assessment, ct);

        return Ok(new AssessmentResponse(
            assessment.Id,
            assessment.ChildId,
            assessment.TeacherUserId,
            assessment.Date,
            assessment.CriterionId,
            assessment.Score,
            assessment.Note,
            assessment.CreatedAtUtc));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var assessment = await _db.Assessments.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (assessment is null)
        {
            return NotFound(new { message = "Đánh giá không tồn tại." });
        }

        _db.Assessments.Remove(assessment);
        await _db.SaveChangesAsync(ct);

        await _events.PublishAsync("assessment.deleted", new { id = assessment.Id, childId = assessment.ChildId }, ct);

        return NoContent();
    }

    [HttpGet("rewards")]
    public async Task<IActionResult> Rewards([FromQuery] string? childId, [FromQuery] DateOnly? date, CancellationToken ct)
    {
        var query = _db.Rewards.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(childId))
        {
            query = query.Where(x => x.ChildId == childId);
        }

        if (date.HasValue)
        {
            query = query.Where(x => x.Date == date.Value);
        }

        var results = await query
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.CreatedAtUtc)
            .Select(x => new RewardResponse(
                x.Id,
                x.ChildId,
                x.TeacherUserId,
                x.Date,
                x.RewardType,
                x.Note,
                x.CreatedAtUtc))
            .ToListAsync(ct);

        return Ok(results);
    }

    [HttpGet("rewards/{id:guid}")]
    public async Task<IActionResult> GetRewardById(Guid id, CancellationToken ct)
    {
        var reward = await _db.Rewards.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (reward is null)
        {
            return NotFound(new { message = "Phần thưởng không tồn tại." });
        }

        return Ok(new RewardResponse(
            reward.Id,
            reward.ChildId,
            reward.TeacherUserId,
            reward.Date,
            reward.RewardType,
            reward.Note,
            reward.CreatedAtUtc));
    }

    [HttpPost("rewards")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> Reward([FromBody] CreateRewardRequest r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.ChildId) || string.IsNullOrWhiteSpace(r.RewardType))
        {
            return BadRequest(new { message = "Học sinh và phần thưởng là bắt buộc." });
        }

        var teacherClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub")?.Value;
        if (!Guid.TryParse(teacherClaim, out var teacher))
        {
            return Unauthorized();
        }

        var reward = new Reward
        {
            Id = Guid.NewGuid(),
            ChildId = r.ChildId.Trim(),
            TeacherUserId = teacher,
            Date = r.Date,
            RewardType = r.RewardType.Trim(),
            Note = r.Note?.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Rewards.Add(reward);
        await _db.SaveChangesAsync(ct);

        await _events.PublishAsync("assessment.rewarded", reward, ct);

        var response = new RewardResponse(
            reward.Id,
            reward.ChildId,
            reward.TeacherUserId,
            reward.Date,
            reward.RewardType,
            reward.Note,
            reward.CreatedAtUtc);

        return CreatedAtAction(nameof(GetRewardById), new { id = reward.Id }, response);
    }

    [HttpPut("rewards/{id:guid}")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> UpdateReward(Guid id, [FromBody] UpdateRewardRequest r, CancellationToken ct)
    {
        var reward = await _db.Rewards.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (reward is null)
        {
            return NotFound(new { message = "Phần thưởng không tồn tại." });
        }

        if (string.IsNullOrWhiteSpace(r.RewardType))
        {
            return BadRequest(new { message = "Loại phần thưởng là bắt buộc." });
        }

        reward.Date = r.Date;
        reward.RewardType = r.RewardType.Trim();
        reward.Note = r.Note?.Trim();

        await _db.SaveChangesAsync(ct);

        await _events.PublishAsync("assessment.reward-updated", reward, ct);

        return Ok(new RewardResponse(
            reward.Id,
            reward.ChildId,
            reward.TeacherUserId,
            reward.Date,
            reward.RewardType,
            reward.Note,
            reward.CreatedAtUtc));
    }

    [HttpDelete("rewards/{id:guid}")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> DeleteReward(Guid id, CancellationToken ct)
    {
        var reward = await _db.Rewards.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (reward is null)
        {
            return NotFound(new { message = "Phần thưởng không tồn tại." });
        }

        _db.Rewards.Remove(reward);
        await _db.SaveChangesAsync(ct);

        await _events.PublishAsync("assessment.reward-deleted", new { id = reward.Id, childId = reward.ChildId }, ct);

        return NoContent();
    }
}
