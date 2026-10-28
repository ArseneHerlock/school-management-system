using System.Security.Claims;
using LearningService.Application.DTOs;
using LearningService.Application.Interfaces;
using LearningService.Domain.Entities;
using LearningService.Domain.Enums;
using LearningService.Infrastructure.Messaging;
using LearningService.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningService.API.Controllers.GoodChildRecords;

[ApiController]
[Authorize]
[Route("api/learning/good-child-records")]
public sealed class GoodChildRecordsController(
    LearningDbContext db,
    IRabbitMqEventPublisher events,
    IChildOwnershipVerifier ownership) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] Guid? childId,
        [FromQuery] int? month,
        [FromQuery] int? year,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new { message = "page phải >= 1, pageSize từ 1 đến 100." });
        if (month is < 1 or > 12)
            return BadRequest(new { message = "month phải từ 1 đến 12." });
        if (year is < 2000 or > 2200)
            return BadRequest(new { message = "year không hợp lệ." });

        var query = db.GoodChildRecords.AsNoTracking().Include(x => x.Flowers).AsQueryable();

        if (childId.HasValue)
            query = query.Where(x => x.ChildId == childId.Value);
        if (month.HasValue)
            query = query.Where(x => x.Month == month.Value);
        if (year.HasValue)
            query = query.Where(x => x.Year == year.Value);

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
        var rows = await query
            .OrderByDescending(x => x.Year)
            .ThenByDescending(x => x.Month)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return Ok(new PageResult<GoodChildRecordDto>(rows.Select(Map).ToList(), page, pageSize, total));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var record = await db.GoodChildRecords
            .AsNoTracking()
            .Include(x => x.Flowers)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (record is null)
            return NotFound(new { message = "Sổ bé ngoan không tồn tại." });

        if (User.IsInRole("PHU_HUYNH") && (!TryUserId(out var accountId) || !await ownership.IsParentOfChildAsync(accountId, record.ChildId, ct)))
            return Forbid();

        return Ok(Map(record));
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> Create([FromBody] CreateGoodChildRecordRequest r, CancellationToken ct)
    {
        if (r.ChildId == Guid.Empty || r.Month is < 1 or > 12 || r.Year is < 2000 or > 2200)
            return BadRequest(new { message = "ChildId, tháng hoặc năm không hợp lệ." });

        if (!TryUserId(out var userId))
            return Unauthorized();

        var existing = await db.GoodChildRecords
            .Include(x => x.Flowers)
            .FirstOrDefaultAsync(x => x.ChildId == r.ChildId && x.Month == r.Month && x.Year == r.Year, ct);

        if (existing is not null)
            return Ok(Map(existing));

        var record = new GoodChildRecord
        {
            Id = Guid.NewGuid(),
            ChildId = r.ChildId,
            TeacherId = userId,
            Month = r.Month,
            Year = r.Year,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        db.GoodChildRecords.Add(record);
        await db.SaveChangesAsync(ct);

        events.Publish("learning.good-child-record.created", new { record.Id, record.ChildId, record.Month, record.Year });

        return CreatedAtAction(nameof(GetById), new { id = record.Id }, Map(record));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateGoodChildRecordRequest r, CancellationToken ct)
    {
        var record = await db.GoodChildRecords.Include(x => x.Flowers).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (record is null)
            return NotFound(new { message = "Sổ bé ngoan không tồn tại." });

        if (!User.IsInRole("ADMIN"))
        {
            if (!TryUserId(out var teacherId))
                return Forbid();
            if (record.TeacherId != teacherId)
                record.TeacherId = teacherId;
        }

        if (r.TeacherComment is not null)
            record.TeacherComment = r.TeacherComment.Trim();
        if (r.ParentFeedback is not null && User.IsInRole("ADMIN"))
            record.ParentFeedback = r.ParentFeedback.Trim();

        record.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        events.Publish("learning.good-child-record.updated", new { record.Id, record.ChildId });

        return Ok(Map(record));
    }

    [HttpPut("{id:guid}/teacher-comment")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> UpdateTeacherComment(Guid id, [FromBody] UpdateTeacherCommentRequest r, CancellationToken ct)
    {
        var record = await db.GoodChildRecords.Include(x => x.Flowers).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (record is null)
            return NotFound(new { message = "Sổ bé ngoan không tồn tại." });

        if (!User.IsInRole("ADMIN"))
        {
            if (!TryUserId(out var teacherId))
                return Forbid();
            if (record.TeacherId != teacherId)
                record.TeacherId = teacherId;
        }

        record.TeacherComment = r.Comment?.Trim();
        record.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        events.Publish("learning.good-child-record.teacher-comment-updated", new { record.Id, record.ChildId });

        return Ok(Map(record));
    }

    [HttpPut("{id:guid}/parent-feedback")]
    [Authorize(Roles = "PHU_HUYNH")]
    public async Task<IActionResult> UpdateParentFeedback(Guid id, [FromBody] UpdateParentFeedbackRequest r, CancellationToken ct)
    {
        var record = await db.GoodChildRecords.Include(x => x.Flowers).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (record is null)
            return NotFound(new { message = "Sổ bé ngoan không tồn tại." });

        if (!TryUserId(out var accountId) || !await ownership.IsParentOfChildAsync(accountId, record.ChildId, ct))
            return Forbid();

        record.ParentFeedback = r.Feedback?.Trim();
        record.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        events.Publish("learning.good-child-record.parent-feedback-updated", new { record.Id, record.ChildId });

        return Ok(Map(record));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var record = await db.GoodChildRecords.Include(x => x.Flowers).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (record is null)
            return NotFound(new { message = "Sổ bé ngoan không tồn tại." });

        if (record.Flowers.Any())
            return Conflict(new { message = "Không thể xóa sổ đã có lịch sử tặng hoa; hãy giữ lại lịch sử hoặc xử lý theo quy trình quản trị." });

        db.GoodChildRecords.Remove(record);
        await db.SaveChangesAsync(ct);

        events.Publish("learning.good-child-record.deleted", new { id = record.Id, childId = record.ChildId });

        return NoContent();
    }

    [HttpGet("{id:guid}/flowers")]
    public async Task<IActionResult> GetFlowers(Guid id, [FromQuery] bool includeRevoked = false, CancellationToken ct = default)
    {
        var record = await db.GoodChildRecords.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (record is null)
            return NotFound(new { message = "Sổ bé ngoan không tồn tại." });

        if (User.IsInRole("PHU_HUYNH") && (!TryUserId(out var accountId) || !await ownership.IsParentOfChildAsync(accountId, record.ChildId, ct)))
            return Forbid();

        var query = db.GoodChildFlowers.AsNoTracking().Where(x => x.GoodChildRecordId == id);
        if (!includeRevoked)
            query = query.Where(x => !x.IsRevoked);

        var list = await query
            .OrderBy(x => x.FlowerDate)
            .ThenBy(x => x.CreatedAtUtc)
            .Select(x => new GoodChildFlowerDto(
                x.Id,
                x.GoodChildRecordId,
                x.FlowerDate,
                x.FlowerType,
                x.Reason,
                x.AwardedBy,
                x.IsRevoked,
                x.RevocationReason,
                x.RevokedBy,
                x.CreatedAtUtc,
                x.RevokedAtUtc))
            .ToListAsync(ct);

        return Ok(list);
    }

    [HttpGet("{id:guid}/flowers/{flowerId:guid}")]
    public async Task<IActionResult> GetFlowerById(Guid id, Guid flowerId, CancellationToken ct)
    {
        var flower = await db.GoodChildFlowers
            .AsNoTracking()
            .Include(x => x.GoodChildRecord)
            .FirstOrDefaultAsync(x => x.Id == flowerId && x.GoodChildRecordId == id, ct);

        if (flower is null)
            return NotFound(new { message = "Hoa không tồn tại." });

        if (User.IsInRole("PHU_HUYNH") && flower.GoodChildRecord is not null)
        {
            if (!TryUserId(out var accountId) || !await ownership.IsParentOfChildAsync(accountId, flower.GoodChildRecord.ChildId, ct))
                return Forbid();
        }

        return Ok(new GoodChildFlowerDto(
            flower.Id,
            flower.GoodChildRecordId,
            flower.FlowerDate,
            flower.FlowerType,
            flower.Reason,
            flower.AwardedBy,
            flower.IsRevoked,
            flower.RevocationReason,
            flower.RevokedBy,
            flower.CreatedAtUtc,
            flower.RevokedAtUtc));
    }

    [HttpPost("{id:guid}/flowers")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> AwardFlower(Guid id, [FromBody] AwardFlowerRequest r, CancellationToken ct)
    {
        if (!TryUserId(out var userId))
            return Unauthorized();

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var record = await db.GoodChildRecords.Include(x => x.Flowers).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (record is null)
            return NotFound(new { message = "Sổ bé ngoan không tồn tại." });

        if (!User.IsInRole("ADMIN") && record.TeacherId != userId)
            record.TeacherId = userId;

        if (r.FlowerDate.Year != record.Year || r.FlowerDate.Month != record.Month)
            return BadRequest(new { message = "Ngày tặng hoa phải thuộc tháng của sổ bé ngoan." });

        var activeDailyCount = record.Flowers.Count(f => f.FlowerType == FlowerType.Daily && !f.IsRevoked);
        if (activeDailyCount >= 4)
            return Conflict(new { message = "Bé đã đủ 4/4 hoa nhỏ trong tháng. Không thể tặng thêm hoa nhỏ." });

        var flower = new GoodChildFlower
        {
            Id = Guid.NewGuid(),
            GoodChildRecordId = id,
            FlowerDate = r.FlowerDate,
            FlowerType = FlowerType.Daily,
            Reason = r.Reason?.Trim(),
            AwardedBy = userId,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.GoodChildFlowers.Add(flower);
        await db.SaveChangesAsync(ct);

        var daily = record.Flowers.Concat(new[] { flower })
            .Where(f => f.FlowerType == FlowerType.Daily && !f.IsRevoked)
            .OrderBy(f => f.FlowerDate)
            .ThenBy(f => f.CreatedAtUtc)
            .ToList();

        var alreadyRedeemed = record.Flowers
            .Where(f => f.FlowerType == FlowerType.Bonus && !f.IsRevoked && f.RedemptionKey.HasValue)
            .Select(f => f.RedemptionKey!.Value)
            .ToHashSet();

        var consumed = daily.Count / 4;
        for (var i = 0; i < consumed; i++)
        {
            var group = daily.Skip(i * 4).Take(4).ToList();
            if (group.Count < 4) break;

            var key = CreateDeterministicRedemptionKey(id, group);
            if (alreadyRedeemed.Contains(key)) continue;

            db.GoodChildFlowers.Add(new GoodChildFlower
            {
                Id = Guid.NewGuid(),
                GoodChildRecordId = id,
                FlowerDate = r.FlowerDate,
                FlowerType = FlowerType.Bonus,
                Reason = "Tự động đổi từ 4 hoa nhỏ.",
                AwardedBy = userId,
                RedemptionKey = key,
                CreatedAtUtc = DateTime.UtcNow
            });
            alreadyRedeemed.Add(key);
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        events.Publish("learning.flower-awarded", new { flower.Id, record.ChildId, flower.FlowerDate });
        events.Publish("learning.good-child-flower.awarded", new { flower.Id, record.ChildId, flower.FlowerDate });

        var fresh = await db.GoodChildRecords.AsNoTracking().Include(z => z.Flowers).FirstAsync(z => z.Id == id, ct);
        return Ok(Map(fresh));
    }

    [HttpPost("{id:guid}/flowers/{flowerId:guid}/revoke")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> RevokeFlower(Guid id, Guid flowerId, [FromBody] RevokeFlowerRequest r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.Reason))
            return BadRequest(new { message = "Lý do thu hồi là bắt buộc." });

        if (!TryUserId(out var userId))
            return Unauthorized();

        var flower = await db.GoodChildFlowers
            .Include(x => x.GoodChildRecord)
            .FirstOrDefaultAsync(x => x.Id == flowerId && x.GoodChildRecordId == id, ct);

        if (flower is null)
            return NotFound(new { message = "Hoa không tồn tại." });

        if (!User.IsInRole("ADMIN") && flower.GoodChildRecord is not null && flower.GoodChildRecord.TeacherId != userId)
            flower.GoodChildRecord.TeacherId = userId;

        if (flower.IsRevoked)
            return Conflict(new { message = "Hoa đã được thu hồi trước đó." });

        if (flower.FlowerType == FlowerType.Daily && await db.GoodChildFlowers.AnyAsync(x => x.GoodChildRecordId == id && x.FlowerType == FlowerType.Bonus && !x.IsRevoked && x.RedemptionKey != null, ct))
            return Conflict(new { message = "Không thể thu hồi hoa nhỏ khi đã phát sinh hoa lớn; cần quy trình đảo giao dịch để bảo toàn lịch sử." });

        flower.IsRevoked = true;
        flower.RevocationReason = r.Reason.Trim();
        flower.RevokedBy = userId;
        flower.RevokedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);

        events.Publish("learning.flower-deleted", new { id = flower.Id, goodChildRecordId = id, childId = flower.GoodChildRecord?.ChildId, isRevoked = true });
        events.Publish("learning.good-child-flower.revoked", new { flower.Id, id, flower.RevokedBy, flower.RevocationReason });

        return Ok(new GoodChildFlowerDto(
            flower.Id,
            flower.GoodChildRecordId,
            flower.FlowerDate,
            flower.FlowerType,
            flower.Reason,
            flower.AwardedBy,
            flower.IsRevoked,
            flower.RevocationReason,
            flower.RevokedBy,
            flower.CreatedAtUtc,
            flower.RevokedAtUtc));
    }

    [HttpDelete("{id:guid}/flowers/{flowerId:guid}")]
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<IActionResult> DeleteFlower(Guid id, Guid flowerId, CancellationToken ct)
    {
        if (!TryUserId(out var userId))
            return Unauthorized();

        var flower = await db.GoodChildFlowers
            .Include(x => x.GoodChildRecord)
            .FirstOrDefaultAsync(x => x.Id == flowerId && x.GoodChildRecordId == id, ct);

        if (flower is null)
            return NotFound(new { message = "Hoa không tồn tại." });

        if (!User.IsInRole("ADMIN") && flower.GoodChildRecord is not null && flower.GoodChildRecord.TeacherId != userId)
            flower.GoodChildRecord.TeacherId = userId;

        var childId = flower.GoodChildRecord?.ChildId;

        db.GoodChildFlowers.Remove(flower);
        await db.SaveChangesAsync(ct);

        events.Publish("learning.flower-deleted", new { id = flowerId, goodChildRecordId = id, childId });

        return NoContent();
    }

    private bool TryUserId(out Guid id) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out id);

    private static Guid CreateDeterministicRedemptionKey(Guid recordId, IReadOnlyList<GoodChildFlower> flowers)
    {
        var text = $"{recordId:N}:{string.Join(":", flowers.Select(f => f.Id.ToString("N")))}";
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text));
        return new Guid(hash.AsSpan(0, 16));
    }

    private static GoodChildRecordDto Map(GoodChildRecord x)
    {
        var flowers = x.Flowers.ToList();
        return new GoodChildRecordDto(
            x.Id,
            x.ChildId,
            x.TeacherId,
            x.Month,
            x.Year,
            x.TeacherComment,
            x.ParentFeedback,
            flowers.Count(f => !f.IsRevoked && f.FlowerType == FlowerType.Daily),
            flowers.Count(f => !f.IsRevoked && f.FlowerType == FlowerType.Bonus),
            x.CreatedAtUtc,
            x.UpdatedAtUtc,
            flowers.OrderBy(f => f.FlowerDate).Select(f => new GoodChildFlowerDto(
                f.Id,
                f.GoodChildRecordId,
                f.FlowerDate,
                f.FlowerType,
                f.Reason,
                f.AwardedBy,
                f.IsRevoked,
                f.RevocationReason,
                f.RevokedBy,
                f.CreatedAtUtc,
                f.RevokedAtUtc)).ToList());
    }
}
