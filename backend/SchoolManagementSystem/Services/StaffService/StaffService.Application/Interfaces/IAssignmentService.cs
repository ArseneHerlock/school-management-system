using StaffService.Application.DTOs.Assignment;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StaffService.Application.Interfaces
{
    public interface IAssignmentService
    {
        Task<IReadOnlyList<AssignmentDto>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<AssignmentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<AssignmentDto>> GetByStaffIdAsync(Guid staffId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<AssignmentDto>> GetByClassIdAsync(Guid classId, CancellationToken cancellationToken = default);

        Task<AssignmentDto> CreateAsync(CreateAssignmentRequest request, CancellationToken cancellationToken = default);

        Task UpdateAsync(Guid id, UpdateAssignmentRequest request, CancellationToken cancellationToken = default);

        Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
