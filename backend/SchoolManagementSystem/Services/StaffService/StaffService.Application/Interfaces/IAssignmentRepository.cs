using StaffService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Application.Interfaces
{
    public interface IAssignmentRepository
    {
        Task<IReadOnlyList<Assignment>> GetAllAsync(
            CancellationToken cancellationToken = default);

        Task<Assignment?> GetByIdAsync(
            Guid assignmentId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Assignment>> GetByStaffIdAsync(
            Guid staffId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Assignment>> GetByClassIdAsync(
            Guid classId,
            CancellationToken cancellationToken = default);

        Task AddAsync(
            Assignment assignment,
            CancellationToken cancellationToken = default);

        Task UpdateAsync(
            Assignment assignment,
            CancellationToken cancellationToken = default);

        Task DeleteAsync(
            Assignment assignment,
            CancellationToken cancellationToken = default);

        Task<bool> HasConflictAsync(
            Guid staffId,
            Guid classId,
            DateOnly startDate,
            DateOnly? endDate,
            Guid? excludedAssignmentId = null,
            CancellationToken cancellationToken = default);
    }
}
