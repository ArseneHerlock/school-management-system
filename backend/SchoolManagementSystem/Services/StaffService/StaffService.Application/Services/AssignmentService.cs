using StaffService.Application.DTOs.Assignment;
using StaffService.Application.Interfaces;
using StaffService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace StaffService.Application.Services
{
    public class AssignmentService : IAssignmentService
    {
        private readonly IAssignmentRepository _assignmentRepository;
        private readonly IStaffRepository _staffRepository;

        public AssignmentService(
            IAssignmentRepository assignmentRepository,
            IStaffRepository staffRepository)
        {
            _assignmentRepository = assignmentRepository;
            _staffRepository = staffRepository;
        }

        public async Task<IReadOnlyList<AssignmentDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var assignments = await _assignmentRepository.GetAllAsync(cancellationToken);
            return assignments.Select(MapToDto).ToList();
        }

        public async Task<AssignmentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var assignment = await _assignmentRepository.GetByIdAsync(id, cancellationToken);
            return assignment == null ? null : MapToDto(assignment);
        }

        public async Task<IReadOnlyList<AssignmentDto>> GetByStaffIdAsync(Guid staffId, CancellationToken cancellationToken = default)
        {
            var assignments = await _assignmentRepository.GetByStaffIdAsync(staffId, cancellationToken);
            return assignments.Select(MapToDto).ToList();
        }

        public async Task<IReadOnlyList<AssignmentDto>> GetByClassIdAsync(Guid classId, CancellationToken cancellationToken = default)
        {
            var assignments = await _assignmentRepository.GetByClassIdAsync(classId, cancellationToken);
            return assignments.Select(MapToDto).ToList();
        }

        public async Task<AssignmentDto> CreateAsync(CreateAssignmentRequest request, CancellationToken cancellationToken = default)
        {
            var staff = await _staffRepository.GetByIdAsync(request.StaffId, cancellationToken);
            if (staff == null)
            {
                throw new KeyNotFoundException("Staff not found.");
            }

            var posName = staff.Position?.PositionName ?? "";
            bool isTeacher = string.IsNullOrWhiteSpace(posName) ||
                             posName.Contains("Teacher", StringComparison.OrdinalIgnoreCase) ||
                             posName.Contains("Giao", StringComparison.OrdinalIgnoreCase) ||
                             posName.Contains("Giáo", StringComparison.OrdinalIgnoreCase) ||
                             posName.Contains("GV", StringComparison.OrdinalIgnoreCase);

            if (!isTeacher)
            {
                throw new InvalidOperationException("Only Teacher can be assigned to a class.");
            }

            var hasConflict = await _assignmentRepository.HasConflictAsync(
                request.StaffId,
                request.ClassId,
                request.StartDate,
                request.EndDate,
                null,
                cancellationToken);

            if (hasConflict)
            {
                throw new InvalidOperationException("Staff already has a conflicting assignment.");
            }

            var assignment = new Assignment
            {
                AssignmentId = Guid.NewGuid(),
                StaffId = request.StaffId,
                ClassId = request.ClassId,
                Role = request.Role,
                StartDate = request.StartDate,
                EndDate = request.EndDate
            };

            await _assignmentRepository.AddAsync(assignment, cancellationToken);

            return MapToDto(assignment);
        }

        public async Task UpdateAsync(Guid id, UpdateAssignmentRequest request, CancellationToken cancellationToken = default)
        {
            var assignment = await _assignmentRepository.GetByIdAsync(id, cancellationToken);
            if (assignment == null)
            {
                throw new KeyNotFoundException("Assignment not found.");
            }

            var staff = await _staffRepository.GetByIdAsync(request.StaffId, cancellationToken);
            if (staff == null)
            {
                throw new KeyNotFoundException("Staff not found.");
            }

            var posName = staff.Position?.PositionName ?? "";
            bool isTeacher = string.IsNullOrWhiteSpace(posName) ||
                             posName.Contains("Teacher", StringComparison.OrdinalIgnoreCase) ||
                             posName.Contains("Giao", StringComparison.OrdinalIgnoreCase) ||
                             posName.Contains("Giáo", StringComparison.OrdinalIgnoreCase) ||
                             posName.Contains("GV", StringComparison.OrdinalIgnoreCase);

            if (!isTeacher)
            {
                throw new InvalidOperationException("Only Teacher can be assigned to a class.");
            }

            var hasConflict = await _assignmentRepository.HasConflictAsync(
                request.StaffId,
                request.ClassId,
                request.StartDate,
                request.EndDate,
                id,
                cancellationToken);

            if (hasConflict)
            {
                throw new InvalidOperationException("Staff already has a conflicting assignment.");
            }

            assignment.StaffId = request.StaffId;
            assignment.ClassId = request.ClassId;
            assignment.Role = request.Role;
            assignment.StartDate = request.StartDate;
            assignment.EndDate = request.EndDate;

            await _assignmentRepository.UpdateAsync(assignment, cancellationToken);
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var assignment = await _assignmentRepository.GetByIdAsync(id, cancellationToken);
            if (assignment == null)
            {
                throw new KeyNotFoundException("Assignment not found.");
            }

            await _assignmentRepository.DeleteAsync(assignment, cancellationToken);
        }

        private static AssignmentDto MapToDto(Assignment assignment)
        {
            return new AssignmentDto
            {
                AssignmentId = assignment.AssignmentId,
                StaffId = assignment.StaffId,
                ClassId = assignment.ClassId,
                Role = assignment.Role,
                StartDate = assignment.StartDate,
                EndDate = assignment.EndDate
            };
        }
    }
}
