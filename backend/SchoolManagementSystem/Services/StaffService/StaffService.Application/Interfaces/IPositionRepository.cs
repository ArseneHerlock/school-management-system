using StaffService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Application.Interfaces
{
    public interface IPositionRepository
    {
        Task<Position?> GetByIdAsync(
            Guid positionId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Position>> GetAllAsync(
            CancellationToken cancellationToken = default);

        Task AddAsync(
            Position position,
            CancellationToken cancellationToken = default);

        Task UpdateAsync(
            Position position,
            CancellationToken cancellationToken = default);

        Task DeleteAsync(
            Position position,
            CancellationToken cancellationToken = default);

        Task<bool> ExistsByCodeAsync(
            string positionCode,
            CancellationToken cancellationToken = default);
    }
}
