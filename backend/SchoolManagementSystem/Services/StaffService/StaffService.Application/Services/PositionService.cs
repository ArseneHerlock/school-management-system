using StaffService.Application.DTOs.Position;
using StaffService.Application.Interfaces;
using StaffService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StaffService.Application.Services
{
    public class PositionService : IPositionService
    {
        private readonly IPositionRepository _positionRepository;

        public PositionService(IPositionRepository positionRepository)
        {
            _positionRepository = positionRepository;
        }

        public async Task<IReadOnlyList<Position>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _positionRepository.GetAllAsync(cancellationToken);
        }

        public async Task<Position?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _positionRepository.GetByIdAsync(id, cancellationToken);
        }

        public async Task<Position> CreateAsync(CreatePositionRequest request, CancellationToken cancellationToken = default)
        {
            if (await _positionRepository.ExistsByCodeAsync(request.PositionCode, cancellationToken))
            {
                throw new InvalidOperationException("PositionCode already exists.");
            }

            var position = new Position
            {
                PositionId = Guid.NewGuid(),
                PositionCode = request.PositionCode,
                PositionName = request.PositionName,
                Description = request.Description,
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            await _positionRepository.AddAsync(position, cancellationToken);

            return position;
        }

        public async Task UpdateAsync(Guid id, UpdatePositionRequest request, CancellationToken cancellationToken = default)
        {
            var position = await _positionRepository.GetByIdAsync(id, cancellationToken);
            if (position == null)
            {
                throw new KeyNotFoundException("Position not found.");
            }

            if (position.PositionCode != request.PositionCode &&
                await _positionRepository.ExistsByCodeAsync(request.PositionCode, cancellationToken))
            {
                throw new InvalidOperationException("PositionCode already exists.");
            }

            position.PositionCode = request.PositionCode;
            position.PositionName = request.PositionName;
            position.Description = request.Description;
            position.UpdatedAt = DateTimeOffset.UtcNow;

            await _positionRepository.UpdateAsync(position, cancellationToken);
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var position = await _positionRepository.GetByIdAsync(id, cancellationToken);
            if (position == null)
            {
                throw new KeyNotFoundException("Position not found.");
            }

            await _positionRepository.DeleteAsync(position, cancellationToken);
        }
    }
}
