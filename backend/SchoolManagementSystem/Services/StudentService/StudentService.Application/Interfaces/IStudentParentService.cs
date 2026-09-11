using StudentService.Application.DTOs;

namespace StudentService.Application.Interfaces;

public interface IStudentParentService
{
    Task<IEnumerable<ParentOfStudentDto>> GetParentsByStudentIdAsync(string studentId, CancellationToken cancellationToken = default);

    Task<IEnumerable<StudentOfParentDto>> GetStudentsByParentIdAsync(string parentId, CancellationToken cancellationToken = default);

    Task<ParentOfStudentDto> AssignParentAsync(string studentId, AssignParentDto dto, CancellationToken cancellationToken = default);

    Task RemoveParentAsync(string studentId, string parentId, CancellationToken cancellationToken = default);
}
