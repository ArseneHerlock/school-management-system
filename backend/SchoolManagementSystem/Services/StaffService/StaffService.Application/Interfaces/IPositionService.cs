using StaffService.Application.DTOs.Position;
using StaffService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StaffService.Application.Interfaces
{
    public interface IPositionService
    {
        Task<IReadOnlyList<Position>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<Position?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

        Task<Position> CreateAsync(CreatePositionRequest request, CancellationToken cancellationToken = default);

        Task UpdateAsync(Guid id, UpdatePositionRequest request, CancellationToken cancellationToken = default);

        Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
