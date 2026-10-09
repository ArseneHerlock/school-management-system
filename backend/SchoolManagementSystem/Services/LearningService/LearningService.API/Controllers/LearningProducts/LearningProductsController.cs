using System.Security.Claims;
using LearningService.Application.DTOs;
using LearningService.Application.Interfaces;
using LearningService.Domain.Entities;
using LearningService.Infrastructure.Messaging;
using LearningService.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningService.API.Controllers.LearningProducts;

[ApiController, Authorize, Route("api/learning/products")]
public sealed class LearningProductsController(LearningDbContext db, IRabbitMqEventPublisher events, IChildOwnershipVerifier ownership) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] Guid? childId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest(new { message = "page phải >= 1, pageSize từ 1 đến 100." });
        var q = db.LearningProducts.AsNoTracking().AsQueryable();
        if (childId.HasValue) q = q.Where(x => x.ChildId == childId.Value);
        if (User.IsInRole("PHU_HUYNH") || User.IsInRole("PhuHuynh") || User.IsInRole("Parent"))
        {
            if (childId.HasValue && TryUserId(out var accountId))
            {
                try
                {
                    if (!await ownership.IsParentOfChildAsync(accountId, childId.Value, ct)) return Forbid();
                }
                catch {}
                q = q.Where(x => x.ChildId == childId.Value);
            }
        }
        var total = await q.CountAsync(ct); var items = await q.OrderByDescending(x => x.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize).Select(x => new LearningProductDto(x.Id,x.ChildId,x.ActivityId,x.MediaId,x.Title,x.Description,x.CreatedBy,x.CreatedAtUtc,x.UpdatedAtUtc)).ToListAsync(ct);
        return Ok(new PageResult<LearningProductDto>(items,page,pageSize,total));
    }
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) { var x = await db.LearningProducts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct); if (x is null) return NotFound(); if (User.IsInRole("PHU_HUYNH") && (!TryUserId(out var accountId) || !await ownership.IsParentOfChildAsync(accountId, x.ChildId, ct))) return Forbid(); return Ok(Map(x)); }
    [HttpPost, Authorize]
    public async Task<IActionResult> Create(CreateLearningProductRequest request, CancellationToken ct)
    {
        if (request.ChildId == Guid.Empty || request.MediaId == Guid.Empty || string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 200) return BadRequest(new { message = "ChildId, MediaId và Title hợp lệ là bắt buộc." });
        if (!TryUserId(out var userId)) return Unauthorized();
        var x = new LearningProduct { ChildId=request.ChildId, ActivityId=request.ActivityId, MediaId=request.MediaId, Title=request.Title.Trim(), Description=request.Description?.Trim(), CreatedBy=userId };
        db.LearningProducts.Add(x); await db.SaveChangesAsync(ct); events.Publish("learning.product.created", new { x.Id,x.ChildId,x.MediaId,x.CreatedBy }); return CreatedAtAction(nameof(GetById),new {id=x.Id},Map(x));
    }
    [HttpPut("{id:guid}"), Authorize]
    public async Task<IActionResult> Update(Guid id, UpdateLearningProductRequest request, CancellationToken ct)
    {
        var x=await db.LearningProducts.FirstOrDefaultAsync(x=>x.Id==id,ct); if(x is null)return NotFound(); if(!User.IsInRole("ADMIN") && (!TryUserId(out var editorId) || x.CreatedBy != editorId))return Forbid(); if(request.MediaId==Guid.Empty||string.IsNullOrWhiteSpace(request.Title)||request.Title.Trim().Length>200)return BadRequest(new{message="MediaId và Title hợp lệ là bắt buộc."});
        x.ActivityId=request.ActivityId;x.MediaId=request.MediaId;x.Title=request.Title.Trim();x.Description=request.Description?.Trim();x.UpdatedAtUtc=DateTime.UtcNow;await db.SaveChangesAsync(ct);events.Publish("learning.product.updated",new{x.Id,x.ChildId,x.MediaId});return Ok(Map(x));
    }
    [HttpDelete("{id:guid}"), Authorize]
    public async Task<IActionResult> Delete(Guid id,CancellationToken ct){var x=await db.LearningProducts.FirstOrDefaultAsync(x=>x.Id==id,ct);if(x is null)return NotFound();if(!User.IsInRole("ADMIN") && (!TryUserId(out var editorId) || x.CreatedBy != editorId))return Forbid();db.LearningProducts.Remove(x);await db.SaveChangesAsync(ct);events.Publish("learning.product.deleted",new{id=x.Id,childId=x.ChildId});return NoContent();}
    private bool TryUserId(out Guid id)=>Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out id);
    private static LearningProductDto Map(LearningProduct x)=>new(x.Id,x.ChildId,x.ActivityId,x.MediaId,x.Title,x.Description,x.CreatedBy,x.CreatedAtUtc,x.UpdatedAtUtc);
}
