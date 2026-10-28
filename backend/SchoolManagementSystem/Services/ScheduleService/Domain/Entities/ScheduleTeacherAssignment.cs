using ScheduleService.Domain.Exceptions;

namespace ScheduleService.Domain.Entities;

public sealed class ScheduleTeacherAssignment
{
    private ScheduleTeacherAssignment() { }
    public Guid Id { get; private set; }
    public Guid ScheduleEntryId { get; private set; }
    public string TeacherId { get; private set; } = string.Empty;
    public string? Subject { get; private set; }
    public ScheduleEntry ScheduleEntry { get; private set; } = null!;

    internal static ScheduleTeacherAssignment Create(Guid scheduleId, string teacherId, string? subject)
    {
        if (string.IsNullOrWhiteSpace(teacherId)) throw new DomainException("Teacher ID is required.");
        return new ScheduleTeacherAssignment { Id = Guid.NewGuid(), ScheduleEntryId = scheduleId, TeacherId = teacherId.Trim(), Subject = string.IsNullOrWhiteSpace(subject) ? null : subject.Trim() };
    }

    internal void UpdateSubject(string? subject)
    {
        Subject = string.IsNullOrWhiteSpace(subject) ? null : subject.Trim();
    }
}
