using StaffService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Application.Interfaces
{
    public interface IStaffRepository
    {
        Task<Staff?> GetByIdAsync(
            Guid staffId,
            CancellationToken cancellationToken = default);

        Task<Staff?> GetByStaffCodeAsync(
            string staffCode,
            CancellationToken cancellationToken = default);

        Task<Staff?> GetByUserIdAsync(
            Guid userId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Staff>> GetAllAsync(
            CancellationToken cancellationToken = default);

        Task AddAsync(
            Staff staff,
            CancellationToken cancellationToken = default);

        Task UpdateAsync(
            Staff staff,
            CancellationToken cancellationToken = default);

        Task DeleteAsync(
            Staff staff,
            CancellationToken cancellationToken = default);

        Task<bool> ExistsByStaffCodeAsync(
            string staffCode,
            CancellationToken cancellationToken = default);

        Task<bool> ExistsByNationalIdAsync(
            string nationalId,
            CancellationToken cancellationToken = default);
    }
}
