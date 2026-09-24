using StaffService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Application.Interfaces
{
    public interface IAssignmentRepository
    {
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

        void Update(Assignment assignment);

        void Delete(Assignment assignment);

        Task<bool> HasConflictAsync(
            Guid staffId,
            Guid classId,
            DateOnly startDate,
            DateOnly? endDate,
            Guid? excludedAssignmentId = null,
            CancellationToken cancellationToken = default);
    }
}
