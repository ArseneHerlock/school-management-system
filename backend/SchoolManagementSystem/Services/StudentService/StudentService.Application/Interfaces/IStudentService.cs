using StudentService.Application.DTOs;

namespace StudentService.Application.Interfaces;

public interface IStudentService
{
    Task<IEnumerable<StudentDto>> GetAllAsync(string? searchTerm = null, string? lopId = null, string? trangThai = null, CancellationToken cancellationToken = default);

    Task<StudentDto> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<StudentDto> CreateAsync(CreateStudentDto dto, CancellationToken cancellationToken = default);

    Task<StudentDto> UpdateAsync(string id, UpdateStudentDto dto, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
}
