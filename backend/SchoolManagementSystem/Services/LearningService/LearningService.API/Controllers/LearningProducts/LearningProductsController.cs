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

[ApiController]
[Authorize]
[Route("api/learning/products")]
public sealed class LearningProductsController(
    LearningDbContext db,
    IRabbitMqEventPublisher events,
    IChildOwnershipVerifier ownership) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] Guid? childId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new { message = "page phải >= 1, pageSize từ 1 đến 100." });

        var query = db.LearningProducts.AsNoTracking().AsQueryable();

        if (childId.HasValue)
            query = query.Where(x => x.ChildId == childId.Value);

        if (User.IsInRole("PHU_HUYNH") || User.IsInRole("PhuHuynh") || User.IsInRole("Parent"))
        {
            if (childId.HasValue && TryUserId(out var accountId))
            {
                try
                {
                    if (!await ownership.IsParentOfChildAsync(accountId, childId.Value, ct))
                        return Forbid();
                }
                catch
                {
                }
                query = query.Where(x => x.ChildId == childId.Value);
            }
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new LearningProductDto(
                x.Id,
                x.ChildId,
                x.ActivityId,
                x.MediaId,
                x.Title,
                x.Description,
                x.CreatedBy,
                x.CreatedAtUtc,
                x.UpdatedAtUtc))
            .ToListAsync(ct);

        return Ok(new PageResult<LearningProductDto>(items, page, pageSize, total));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var product = await db.LearningProducts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (product is null)
            return NotFound(new { message = "Sản phẩm học tập không tồn tại." });

        if (User.IsInRole("PHU_HUYNH") && (!TryUserId(out var accountId) || !await ownership.IsParentOfChildAsync(accountId, product.ChildId, ct)))
            return Forbid();

        return Ok(Map(product));
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] CreateLearningProductRequest request, CancellationToken ct)
    {
        if (request.ChildId == Guid.Empty || request.MediaId == Guid.Empty || string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 200)
            return BadRequest(new { message = "ChildId, MediaId và Title hợp lệ là bắt buộc." });

        if (!TryUserId(out var userId))
            return Unauthorized();

        var product = new LearningProduct
        {
            Id = Guid.NewGuid(),
            ChildId = request.ChildId,
            ActivityId = request.ActivityId,
            MediaId = request.MediaId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            CreatedBy = userId,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.LearningProducts.Add(product);
        await db.SaveChangesAsync(ct);

        events.Publish("learning.product-created", new { product.Id, product.ChildId, product.MediaId, product.CreatedBy });
        events.Publish("learning.product.created", new { product.Id, product.ChildId, product.MediaId, product.CreatedBy });

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, Map(product));
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateLearningProductRequest request, CancellationToken ct)
    {
        var product = await db.LearningProducts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (product is null)
            return NotFound(new { message = "Sản phẩm học tập không tồn tại." });

        if (!User.IsInRole("ADMIN") && !User.IsInRole("GIAO_VIEN") && (!TryUserId(out var editorId) || product.CreatedBy != editorId))
            return Forbid();

        if (request.MediaId == Guid.Empty || string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 200)
            return BadRequest(new { message = "MediaId và Title hợp lệ là bắt buộc." });

        product.ActivityId = request.ActivityId;
        product.MediaId = request.MediaId;
        product.Title = request.Title.Trim();
        product.Description = request.Description?.Trim();
        product.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);

        events.Publish("learning.product-updated", new { product.Id, product.ChildId, product.MediaId });
        events.Publish("learning.product.updated", new { product.Id, product.ChildId, product.MediaId });

        return Ok(Map(product));
    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var product = await db.LearningProducts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (product is null)
            return NotFound(new { message = "Sản phẩm học tập không tồn tại." });

        if (!User.IsInRole("ADMIN") && !User.IsInRole("GIAO_VIEN") && (!TryUserId(out var editorId) || product.CreatedBy != editorId))
            return Forbid();

        db.LearningProducts.Remove(product);
        await db.SaveChangesAsync(ct);

        events.Publish("learning.product-deleted", new { id = product.Id, childId = product.ChildId });
        events.Publish("learning.product.deleted", new { id = product.Id, childId = product.ChildId });

        return NoContent();
    }

    private bool TryUserId(out Guid id) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out id);

    private static LearningProductDto Map(LearningProduct x) =>
        new(x.Id, x.ChildId, x.ActivityId, x.MediaId, x.Title, x.Description, x.CreatedBy, x.CreatedAtUtc, x.UpdatedAtUtc);
}
