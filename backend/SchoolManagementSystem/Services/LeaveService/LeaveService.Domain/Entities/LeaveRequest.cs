using LeaveService.Domain.Enums;
namespace LeaveService.Domain.Entities;
public sealed class LeaveRequest
{
    public Guid Id { get; set; }
    public LeaveSubjectType SubjectType { get; set; }
    public Guid RequesterUserId { get; set; }
    public string? ChildId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Note { get; set; }
    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
    public Guid? ReviewerUserId { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAtUtc { get; set; }
}
