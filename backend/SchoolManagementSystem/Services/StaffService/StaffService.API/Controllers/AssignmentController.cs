using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Messaging;
using StaffService.Application.DTOs.Assignment;
using StaffService.Application.Interfaces;
using StaffService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace StaffService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AssignmentController : ControllerBase
    {
        private readonly IAssignmentRepository _assignmentRepository;
        private readonly IStaffRepository _staffRepository;
        private readonly IRabbitMqEventPublisher _publisher;

        public AssignmentController(
            IAssignmentRepository assignmentRepository,
            IStaffRepository staffRepository,
            IRabbitMqEventPublisher publisher)
        {
            _assignmentRepository = assignmentRepository;
            _staffRepository = staffRepository;
            _publisher = publisher;
        }

        // =========================================================
        // GET: api/Assignment
        // =========================================================
        [HttpGet]
        public async Task<ActionResult<IEnumerable<AssignmentDto>>> GetAll(
            [FromQuery] Guid? staffId = null,
            [FromQuery] Guid? classId = null,
            CancellationToken ct = default)
        {
            if (staffId.HasValue)
            {
                var staffAssignments = await _assignmentRepository.GetByStaffIdAsync(staffId.Value, ct);
                return Ok(staffAssignments.Select(MapToDto));
            }

            if (classId.HasValue)
            {
                var classAssignments = await _assignmentRepository.GetByClassIdAsync(classId.Value, ct);
                return Ok(classAssignments.Select(MapToDto));
            }

            var assignments = await _assignmentRepository.GetAllAsync(ct);
            var result = assignments.Select(MapToDto);
            return Ok(result);
        }

        // =========================================================
        // GET: api/Assignment/{id}
        // =========================================================
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<AssignmentDto>> GetById(Guid id, CancellationToken ct = default)
        {
            var assignment =
                await _assignmentRepository.GetByIdAsync(id, ct);

            if (assignment == null)
                return NotFound();

            return Ok(MapToDto(assignment));
        }

        // =========================================================
        // GET: api/Assignment/staff/{staffId}
        // =========================================================
        [HttpGet("staff/{staffId:guid}")]
        public async Task<ActionResult<IEnumerable<AssignmentDto>>> GetByStaffId(
            Guid staffId,
            CancellationToken ct = default)
        {
            var assignments =
                await _assignmentRepository.GetByStaffIdAsync(staffId, ct);

            var result = assignments.Select(MapToDto);

            return Ok(result);
        }

        // =========================================================
        // GET: api/Assignment/class/{classId}
        // =========================================================
        [HttpGet("class/{classId:guid}")]
        public async Task<ActionResult<IEnumerable<AssignmentDto>>> GetByClassId(
            Guid classId,
            CancellationToken ct = default)
        {
            var assignments =
                await _assignmentRepository.GetByClassIdAsync(classId, ct);

            var result = assignments.Select(MapToDto);

            return Ok(result);
        }

        // =========================================================
        // POST: api/Assignment
        // =========================================================
        [Authorize(Roles = "ADMIN,Admin")]
        [HttpPost]
        public async Task<ActionResult<AssignmentDto>> Create(
            CreateAssignmentRequest request,
            CancellationToken ct = default)
        {
            var staff =
                await _staffRepository.GetByIdAsync(request.StaffId, ct);

            if (staff == null)
                return NotFound("Staff not found.");

            var posName = staff.Position?.PositionName ?? "";
            bool isTeacher = string.IsNullOrWhiteSpace(posName) ||
                             posName.Contains("Teacher", StringComparison.OrdinalIgnoreCase) ||
                             posName.Contains("Giao", StringComparison.OrdinalIgnoreCase) ||
                             posName.Contains("Giáo", StringComparison.OrdinalIgnoreCase) ||
                             posName.Contains("GV", StringComparison.OrdinalIgnoreCase);

            if (!isTeacher)
            {
                return BadRequest(
                    "Only Teacher can be assigned to a class.");
            }

            var hasConflict =
                await _assignmentRepository.HasConflictAsync(
                    request.StaffId,
                    request.ClassId,
                    request.StartDate,
                    request.EndDate,
                    null,
                    ct);

            if (hasConflict)
            {
                return Conflict(
                    "Staff already has a conflicting assignment.");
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

            await _assignmentRepository.AddAsync(assignment, ct);

            await _publisher.PublishAsync("assignment.created", new
            {
                assignmentId = assignment.AssignmentId,
                staffId = assignment.StaffId,
                classId = assignment.ClassId,
                role = assignment.Role.ToString(),
                startDate = assignment.StartDate.ToString("yyyy-MM-dd"),
                endDate = assignment.EndDate?.ToString("yyyy-MM-dd")
            }, ct);

            var result = MapToDto(assignment);

            return CreatedAtAction(
                nameof(GetById),
                new { id = assignment.AssignmentId },
                result);
        }

        // =========================================================
        // PUT: api/Assignment/{id}
        // =========================================================
        [Authorize(Roles = "ADMIN,Admin")]
        [HttpPut("{id:guid}")]
        public async Task<ActionResult> Update(
            Guid id,
            UpdateAssignmentRequest request,
            CancellationToken ct = default)
        {
            var assignment =
                await _assignmentRepository.GetByIdAsync(id, ct);

            if (assignment == null)
                return NotFound();

            var staff =
                await _staffRepository.GetByIdAsync(request.StaffId, ct);

            if (staff == null)
                return NotFound("Staff not found.");

            var posName = staff.Position?.PositionName ?? "";
            bool isTeacher = string.IsNullOrWhiteSpace(posName) ||
                             posName.Contains("Teacher", StringComparison.OrdinalIgnoreCase) ||
                             posName.Contains("Giao", StringComparison.OrdinalIgnoreCase) ||
                             posName.Contains("Giáo", StringComparison.OrdinalIgnoreCase) ||
                             posName.Contains("GV", StringComparison.OrdinalIgnoreCase);

            if (!isTeacher)
            {
                return BadRequest(
                    "Only Teacher can be assigned to a class.");
            }

            var hasConflict =
                await _assignmentRepository.HasConflictAsync(
                    request.StaffId,
                    request.ClassId,
                    request.StartDate,
                    request.EndDate,
                    id,
                    ct);

            if (hasConflict)
            {
                return Conflict(
                    "Staff already has a conflicting assignment.");
            }

            assignment.StaffId = request.StaffId;
            assignment.ClassId = request.ClassId;
            assignment.Role = request.Role;
            assignment.StartDate = request.StartDate;
            assignment.EndDate = request.EndDate;

            await _assignmentRepository.UpdateAsync(assignment, ct);

            await _publisher.PublishAsync("assignment.updated", new
            {
                assignmentId = assignment.AssignmentId,
                staffId = assignment.StaffId,
                classId = assignment.ClassId,
                role = assignment.Role.ToString(),
                startDate = assignment.StartDate.ToString("yyyy-MM-dd"),
                endDate = assignment.EndDate?.ToString("yyyy-MM-dd")
            }, ct);

            return NoContent();
        }

        // =========================================================
        // DELETE: api/Assignment/{id}
        // =========================================================
        [Authorize(Roles = "ADMIN,Admin")]
        [HttpDelete("{id:guid}")]
        public async Task<ActionResult> Delete(Guid id, CancellationToken ct = default)
        {
            var assignment =
                await _assignmentRepository.GetByIdAsync(id, ct);

            if (assignment == null)
                return NotFound();

            await _assignmentRepository.DeleteAsync(assignment, ct);

            await _publisher.PublishAsync("assignment.deleted", new
            {
                assignmentId = id,
                staffId = assignment.StaffId,
                classId = assignment.ClassId
            }, ct);

            return NoContent();
        }

        // =========================================================
        // Mapping Entity -> DTO
        // =========================================================
        private static AssignmentDto MapToDto(
            Assignment assignment)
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
