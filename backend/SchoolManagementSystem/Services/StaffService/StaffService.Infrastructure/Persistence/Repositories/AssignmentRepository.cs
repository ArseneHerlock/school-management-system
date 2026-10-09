using Microsoft.EntityFrameworkCore;
using StaffService.Application.Interfaces;
using StaffService.Domain.Entities;
using StaffService.Infrastructure.Persistence;

namespace StaffService.Infrastructure.Repositories
{
    public class AssignmentRepository : IAssignmentRepository
    {
        private readonly StaffDbContext _context;

        public AssignmentRepository(StaffDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<Assignment>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.Assignments
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<Assignment?> GetByIdAsync(
            Guid assignmentId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Assignments
                .Include(x => x.Staff)
                    .ThenInclude(x => x.Position)
                .FirstOrDefaultAsync(
                    x => x.AssignmentId == assignmentId,
                    cancellationToken);
        }

        public async Task<IReadOnlyList<Assignment>> GetByStaffIdAsync(
            Guid staffId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Assignments
                .Where(x => x.StaffId == staffId)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Assignment>> GetByClassIdAsync(
            Guid classId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Assignments
                .Where(x => x.ClassId == classId)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task AddAsync(
            Assignment assignment,
            CancellationToken cancellationToken = default)
        {
            await _context.Assignments.AddAsync(
                assignment,
                cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateAsync(
            Assignment assignment,
            CancellationToken cancellationToken = default)
        {
            _context.Assignments.Update(assignment);

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(
            Assignment assignment,
            CancellationToken cancellationToken = default)
        {
            _context.Assignments.Remove(assignment);

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> HasConflictAsync(
            Guid staffId,
            Guid classId,
            DateOnly startDate,
            DateOnly? endDate,
            Guid? excludedAssignmentId = null,
            CancellationToken cancellationToken = default)
        {
            var query = _context.Assignments
                .Where(x =>
                    x.StaffId == staffId &&
                    x.ClassId == classId);

            if (excludedAssignmentId.HasValue)
            {
                query = query.Where(
                    x => x.AssignmentId != excludedAssignmentId.Value);
            }

            return await query.AnyAsync(
                x =>
                    x.StartDate <= (endDate ?? DateOnly.MaxValue) &&
                    (x.EndDate == null || x.EndDate >= startDate),
                cancellationToken);
        }
    }
}