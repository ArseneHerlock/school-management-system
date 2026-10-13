using ParentService.Application.DTOs;

namespace ParentService.Application.Interfaces;

public interface IParentService
{
    Task<ParentDto?> GetByTaiKhoanIdAsync(string taiKhoanId, CancellationToken cancellationToken = default);
    Task<IEnumerable<ParentDto>> GetAllAsync(string? searchTerm = null, CancellationToken cancellationToken = default);

    Task<ParentDto> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<ParentDto> CreateAsync(CreateParentDto dto, CancellationToken cancellationToken = default);

    Task<ParentDto> UpdateAsync(string id, UpdateParentDto dto, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
}
