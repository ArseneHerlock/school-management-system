using Microsoft.EntityFrameworkCore;
using StaffService.Application.Interfaces;
using StaffService.Domain.Entities;
using StaffService.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Infrastructure.Repositories
{
    public class PositionRepository : IPositionRepository
    {
        private readonly StaffDbContext _context;

        public PositionRepository(StaffDbContext context)
        {
            _context = context;
        }

        public async Task<Position?> GetByIdAsync(
            Guid positionId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Positions
                .FirstOrDefaultAsync(
                    x => x.PositionId == positionId,
                    cancellationToken);
        }

        public async Task<IReadOnlyList<Position>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.Positions
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task AddAsync(
            Position position,
            CancellationToken cancellationToken = default)
        {
            await _context.Positions.AddAsync(
                position,
                cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateAsync(
            Position position,
            CancellationToken cancellationToken = default)
        {
            _context.Positions.Update(position);

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(
            Position position,
            CancellationToken cancellationToken = default)
        {
            _context.Positions.Remove(position);

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> ExistsByCodeAsync(
            string positionCode,
            CancellationToken cancellationToken = default)
        {
            return await _context.Positions
                .AnyAsync(
                    x => x.PositionCode == positionCode,
                    cancellationToken);
        }
    }
}
