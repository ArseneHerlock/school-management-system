using Microsoft.EntityFrameworkCore;
using StaffService.Application.Interfaces;
using StaffService.Domain.Entities;
using StaffService.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Infrastructure.Repositories
{
    public class StaffRepository : IStaffRepository
    {
        private readonly StaffDbContext _context;

        public StaffRepository(StaffDbContext context)
        {
            _context = context;
        }

        public async Task<Staff?> GetByIdAsync(
            Guid staffId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Staffs
                .Include(x => x.Position)
                .FirstOrDefaultAsync(
                    x => x.StaffId == staffId,
                    cancellationToken);
        }

        public async Task<Staff?> GetByStaffCodeAsync(
            string staffCode,
            CancellationToken cancellationToken = default)
        {
            return await _context.Staffs
                .FirstOrDefaultAsync(
                    x => x.StaffCode == staffCode,
                    cancellationToken);
        }

        public async Task<Staff?> GetByUserIdAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Staffs
                .FirstOrDefaultAsync(
                    x => x.UserId == userId,
                    cancellationToken);
        }

        public async Task<IReadOnlyList<Staff>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.Staffs
                .Include(x => x.Position)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task AddAsync(
            Staff staff,
            CancellationToken cancellationToken = default)
        {
            await _context.Staffs.AddAsync(staff, cancellationToken);
        }

        public void Update(Staff staff)
        {
            _context.Staffs.Update(staff);
        }

        public void Delete(Staff staff)
        {
            _context.Staffs.Remove(staff);
        }

        public async Task<bool> ExistsByStaffCodeAsync(
            string staffCode,
            CancellationToken cancellationToken = default)
        {
            return await _context.Staffs
                .AnyAsync(
                    x => x.StaffCode == staffCode,
                    cancellationToken);
        }

        public async Task<bool> ExistsByNationalIdAsync(
            string nationalId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Staffs
                .AnyAsync(
                    x => x.NationalId == nationalId,
                    cancellationToken);
        }
    }
}
