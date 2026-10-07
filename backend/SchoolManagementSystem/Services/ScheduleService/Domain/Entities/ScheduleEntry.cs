using ScheduleService.Domain.Enums;
using ScheduleService.Domain.Exceptions;

namespace ScheduleService.Domain.Entities;

public sealed class ScheduleEntry
{
    private readonly List<ScheduleTeacherAssignment> _teacherAssignments = [];

    private ScheduleEntry() { }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public ScheduleType Type { get; private set; }
    public DateOnly Date { get; private set; }
    public TimeOnly? StartTime { get; private set; }
    public TimeOnly? EndTime { get; private set; }
    public string? Location { get; private set; }
    public string? ClassId { get; private set; }
    public bool IsSchoolWide { get; private set; }
    public string CreatedByUserId { get; private set; } = string.Empty;
    public string CreatedByRole { get; private set; } = string.Empty;
    public ScheduleStatus Status { get; private set; }
    public string? ApprovedByUserId { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public IReadOnlyCollection<ScheduleTeacherAssignment> TeacherAssignments => _teacherAssignments.AsReadOnly();

    public static ScheduleEntry Create(string title, string? description, ScheduleType type, DateOnly date,
        TimeOnly? startTime, TimeOnly? endTime, string? location, string? classId, bool schoolWide,
        string creatorId, string creatorRole, bool autoApprove)
    {
        Validate(title, date, startTime, endTime, classId, schoolWide, creatorId, type);
        return new ScheduleEntry
        {
            Id = Guid.NewGuid(), Title = title.Trim(), Description = Clean(description), Type = type, Date = date,
            StartTime = startTime, EndTime = endTime, Location = Clean(location), ClassId = Clean(classId),
            IsSchoolWide = schoolWide, CreatedByUserId = creatorId.Trim(), CreatedByRole = creatorRole.Trim(),
            Status = autoApprove ? ScheduleStatus.Approved : ScheduleStatus.Pending,
            ApprovedByUserId = autoApprove ? creatorId.Trim() : null,
            ApprovedAt = autoApprove ? DateTimeOffset.UtcNow : null,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Update(string title, string? description, ScheduleType type, DateOnly date,
        TimeOnly? startTime, TimeOnly? endTime, string? location, string? classId, bool schoolWide, bool requiresApproval)
    {
        Validate(title, date, startTime, endTime, classId, schoolWide, CreatedByUserId, type);
        Title = title.Trim(); Description = Clean(description); Type = type; Date = date; StartTime = startTime;
        EndTime = endTime; Location = Clean(location); ClassId = Clean(classId); IsSchoolWide = schoolWide;
        UpdatedAt = DateTimeOffset.UtcNow;
        if (requiresApproval)
        {
            Status = ScheduleStatus.Pending; ApprovedByUserId = null; ApprovedAt = null; RejectionReason = null;
        }
    }

    public void Approve(string approverId)
    {
        if (Status == ScheduleStatus.Approved) return;
        if (string.IsNullOrWhiteSpace(approverId)) throw new DomainException("Approver is required.");
        Status = ScheduleStatus.Approved; ApprovedByUserId = approverId.Trim(); ApprovedAt = DateTimeOffset.UtcNow; RejectionReason = null; UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Reject(string approverId, string reason)
    {
        if (string.IsNullOrWhiteSpace(approverId)) throw new DomainException("Approver is required.");
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainException("Rejection reason is required.");
        Status = ScheduleStatus.Rejected; ApprovedByUserId = approverId.Trim(); ApprovedAt = DateTimeOffset.UtcNow; RejectionReason = reason.Trim(); UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void AssignTeacher(string teacherId, string? subject = null)
    {
        if (string.IsNullOrWhiteSpace(teacherId)) throw new DomainException("Teacher ID is required.");
        if (_teacherAssignments.Any(x => x.TeacherId == teacherId.Trim())) return;
        _teacherAssignments.Add(ScheduleTeacherAssignment.Create(Id, teacherId, subject));
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void RemoveTeacher(string teacherId)
    {
        var assignment = _teacherAssignments.FirstOrDefault(x => x.TeacherId == teacherId.Trim());
        if (assignment is null) return;
        _teacherAssignments.Remove(assignment);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ReplaceTeachers(IEnumerable<(string TeacherId, string? Subject)> teachers)
    {
        _teacherAssignments.Clear();
        foreach (var teacher in teachers.DistinctBy(x => x.TeacherId.Trim(), StringComparer.OrdinalIgnoreCase)) AssignTeacher(teacher.TeacherId, teacher.Subject);
    }

    private static void Validate(string title, DateOnly date, TimeOnly? start, TimeOnly? end, string? classId, bool schoolWide, string creatorId, ScheduleType type)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("Title is required.");
        if (title.Trim().Length > 250) throw new DomainException("Title cannot exceed 250 characters.");
        if (start.HasValue != end.HasValue) throw new DomainException("Start and end time must be supplied together.");
        if (start.HasValue && end <= start) throw new DomainException("End time must be after start time.");
        if (!schoolWide && string.IsNullOrWhiteSpace(classId)) throw new DomainException("Class ID is required for class schedules.");
        if (schoolWide && !string.IsNullOrWhiteSpace(classId)) throw new DomainException("A school-wide schedule cannot also target a class.");
        if (string.IsNullOrWhiteSpace(creatorId)) throw new DomainException("Creator ID is required.");
        if (!Enum.IsDefined(type)) throw new DomainException("Invalid schedule type.");
        _ = date;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
