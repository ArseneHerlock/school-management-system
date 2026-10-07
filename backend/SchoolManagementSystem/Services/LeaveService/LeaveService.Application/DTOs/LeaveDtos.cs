using LeaveService.Domain.Enums;
namespace LeaveService.Application.DTOs;
public sealed record CreateLeaveRequest(LeaveSubjectType SubjectType, string? ChildId, DateOnly FromDate, DateOnly ToDate, string Reason, string? Note);
public sealed record ReviewLeaveRequest(bool Approve, string? Note);
public sealed record LeaveResponse(Guid Id, LeaveSubjectType SubjectType, Guid RequesterUserId, string? ChildId, DateOnly FromDate, DateOnly ToDate, string Reason, string? Note, LeaveStatus Status, Guid? ReviewerUserId, string? ReviewNote, DateTime CreatedAtUtc, DateTime? ReviewedAtUtc);
