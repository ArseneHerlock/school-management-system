using Microsoft.EntityFrameworkCore;
using ScheduleService.Application.DTOs;
using ScheduleService.Application.Exceptions;
using ScheduleService.Application.Interfaces;
using ScheduleService.Domain.Entities;
using ScheduleService.Domain.Enums;

namespace ScheduleService.Application.Services;

public sealed class ScheduleApplicationService(IScheduleRepository repository, IEventPublisher publisher) : IScheduleApplicationService
{
    public async Task<IReadOnlyList<ScheduleDto>> GetAsync(ScheduleFilter filter, string role, string? userId, CancellationToken ct)
    {
        var q = repository.Query().AsNoTracking();
        if (filter.From.HasValue) q = q.Where(x => x.Date >= filter.From.Value);
        if (filter.To.HasValue) q = q.Where(x => x.Date <= filter.To.Value);
        if (!string.IsNullOrWhiteSpace(filter.ClassId)) q = q.Where(x => x.IsSchoolWide || x.ClassId == filter.ClassId);
        if (filter.Status.HasValue) q = q.Where(x => x.Status == filter.Status.Value);
        if (filter.Type.HasValue) q = q.Where(x => x.Type == filter.Type.Value);
        if (role == "teacher" && !string.IsNullOrWhiteSpace(userId)) q = q.Where(x => x.Status == ScheduleStatus.Approved || x.CreatedByUserId == userId || x.TeacherAssignments.Any(t => t.TeacherId == userId));
        else if (role == "parent") q = q.Where(x => x.Status == ScheduleStatus.Approved);
        return (await q.Include(x => x.TeacherAssignments).OrderBy(x => x.Date).ThenBy(x => x.StartTime).ToListAsync(ct)).Select(Map).ToList();
    }

    public async Task<ScheduleDto> GetByIdAsync(Guid id, string role, string? userId, string? classId, CancellationToken ct)
    {
        var x = await repository.Query().AsNoTracking().Include(x => x.TeacherAssignments).SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Schedule not found.");
        if (role == "parent" && (x.Status != ScheduleStatus.Approved || (!x.IsSchoolWide && x.ClassId != classId))) throw new NotFoundException("Schedule not found.");
        if (role == "teacher" && x.Status != ScheduleStatus.Approved && x.CreatedByUserId != userId && !x.TeacherAssignments.Any(t => t.TeacherId == userId)) throw new NotFoundException("Schedule not found.");
        return Map(x);
    }

    public async Task<ScheduleDto> CreateAsync(CreateScheduleRequest r, string userId, string role, CancellationToken ct)
    {
        var admin = role == "admin";
        var x = ScheduleEntry.Create(r.Title, r.Description, r.Type, r.Date, r.StartTime, r.EndTime, r.Location, r.ClassId, r.IsSchoolWide, userId, role, admin);
        if (r.Teachers is not null) x.ReplaceTeachers(r.Teachers.Select(t => (t.TeacherId, t.Subject)));
        await repository.AddAsync(x, ct); await repository.SaveChangesAsync(ct);
        await publisher.PublishAsync("schedule.created", new { x.Id, x.Date, x.ClassId, x.Status }, ct);
        return Map(x);
    }

    public async Task<ScheduleDto> UpdateAsync(Guid id, UpdateScheduleRequest r, string userId, string role, CancellationToken ct)
    {
        var x = await repository.GetAsync(id, ct) ?? throw new NotFoundException("Schedule not found.");
        var admin = role == "admin";
        if (!admin && x.CreatedByUserId != userId && !x.TeacherAssignments.Any(t => t.TeacherId == userId)) throw new ForbiddenException("You cannot update this schedule.");
        x.Update(r.Title, r.Description, r.Type, r.Date, r.StartTime, r.EndTime, r.Location, r.ClassId, r.IsSchoolWide, !admin);
        if (r.Teachers is not null) x.ReplaceTeachers(r.Teachers.Select(t => (t.TeacherId, t.Subject)));
        await repository.SaveChangesAsync(ct); await publisher.PublishAsync("schedule.updated", new { x.Id, x.Status }, ct); return Map(x);
    }

    public async Task DeleteAsync(Guid id, string userId, string role, CancellationToken ct)
    {
        var x = await repository.GetAsync(id, ct) ?? throw new NotFoundException("Schedule not found.");
        if (role != "admin" && x.CreatedByUserId != userId) throw new ForbiddenException("You cannot delete this schedule.");
        repository.Remove(x); await repository.SaveChangesAsync(ct); await publisher.PublishAsync("schedule.deleted", new { Id = id }, ct);
    }

    public async Task<ScheduleDto> ApproveAsync(Guid id, string adminId, CancellationToken ct)
    {
        var x = await repository.GetAsync(id, ct) ?? throw new NotFoundException("Schedule not found."); x.Approve(adminId); await repository.SaveChangesAsync(ct); await publisher.PublishAsync("schedule.approved", new { x.Id, x.ApprovedByUserId }, ct); return Map(x);
    }

    public async Task<ScheduleDto> RejectAsync(Guid id, string adminId, string reason, CancellationToken ct)
    {
        var x = await repository.GetAsync(id, ct) ?? throw new NotFoundException("Schedule not found."); x.Reject(adminId, reason); await repository.SaveChangesAsync(ct); await publisher.PublishAsync("schedule.rejected", new { x.Id, x.RejectionReason }, ct); return Map(x);
    }

    private static ScheduleDto Map(ScheduleEntry x) => new(x.Id, x.Title, x.Description, x.Type, x.Date, x.StartTime, x.EndTime, x.Location, x.ClassId, x.IsSchoolWide, x.CreatedByUserId, x.CreatedByRole, x.Status, x.ApprovedByUserId, x.ApprovedAt, x.RejectionReason, x.TeacherAssignments.Select(t => new ScheduleTeacherDto(t.TeacherId, t.Subject)).ToList());
}
