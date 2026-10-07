using ScheduleService.Domain.Enums;

namespace ScheduleService.Application.DTOs;

public sealed record TeacherAssignmentRequest(string TeacherId, string? Subject);
public sealed record CreateScheduleRequest(string Title, string? Description, ScheduleType Type, DateOnly Date, TimeOnly? StartTime, TimeOnly? EndTime, string? Location, string? ClassId, bool IsSchoolWide, IReadOnlyCollection<TeacherAssignmentRequest>? Teachers);
public sealed record UpdateScheduleRequest(string Title, string? Description, ScheduleType Type, DateOnly Date, TimeOnly? StartTime, TimeOnly? EndTime, string? Location, string? ClassId, bool IsSchoolWide, IReadOnlyCollection<TeacherAssignmentRequest>? Teachers);
public sealed record ScheduleFilter(DateOnly? From, DateOnly? To, string? ClassId, string? TeacherId, ScheduleStatus? Status, ScheduleType? Type);
public sealed record ScheduleTeacherDto(string TeacherId, string? Subject);
public sealed record ScheduleDto(Guid Id, string Title, string? Description, ScheduleType Type, DateOnly Date, TimeOnly? StartTime, TimeOnly? EndTime, string? Location, string? ClassId, bool IsSchoolWide, string CreatedByUserId, string CreatedByRole, ScheduleStatus Status, string? ApprovedByUserId, DateTimeOffset? ApprovedAt, string? RejectionReason, IReadOnlyCollection<ScheduleTeacherDto> Teachers);
