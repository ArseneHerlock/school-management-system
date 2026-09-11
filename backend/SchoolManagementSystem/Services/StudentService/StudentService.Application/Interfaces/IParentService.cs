using StudentService.Application.DTOs;

namespace StudentService.Application.Interfaces;

public interface IParentService
{
    Task<IEnumerable<ParentDto>> GetAllAsync(string? searchTerm = null, CancellationToken cancellationToken = default);

    Task<ParentDto> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<ParentDto> CreateAsync(CreateParentDto dto, CancellationToken cancellationToken = default);

    Task<ParentDto> UpdateAsync(string id, UpdateParentDto dto, CancellationToken cancellationToken = default);
}
