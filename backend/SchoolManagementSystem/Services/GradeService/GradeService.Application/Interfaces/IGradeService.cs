using GradeService.Application.DTOs;

namespace GradeService.Application.Interfaces;

public interface IGradeService
{
    Task<IEnumerable<GradeDto>> GetAllAsync(string? search = null, CancellationToken cancellationToken = default);
    Task<GradeDto> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<GradeDto> CreateAsync(CreateGradeDto dto, CancellationToken cancellationToken = default);
    Task<GradeDto> UpdateAsync(string id, UpdateGradeDto dto, CancellationToken cancellationToken = default);
    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}