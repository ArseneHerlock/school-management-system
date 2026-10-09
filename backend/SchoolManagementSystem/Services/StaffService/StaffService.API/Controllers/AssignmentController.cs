using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using StaffService.Application.DTOs.Assignment;
using StaffService.Application.Interfaces;
using StaffService.Domain.Entities;

namespace StaffService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
[Authorize]
    public class AssignmentController : ControllerBase
    {
        private readonly IAssignmentRepository _assignmentRepository;
        private readonly IStaffRepository _staffRepository;

        public AssignmentController(
            IAssignmentRepository assignmentRepository,
            IStaffRepository staffRepository)
        {
            _assignmentRepository = assignmentRepository;
            _staffRepository = staffRepository;
        }

        // =========================================================
        // GET: api/Assignment
        // =========================================================
        [HttpGet]
        public async Task<ActionResult<IEnumerable<AssignmentDto>>> GetAll()
        {
            var assignments = await _assignmentRepository.GetAllAsync();
            var result = assignments.Select(MapToDto);
            return Ok(result);
        }

        // =========================================================
        // GET: api/Assignment/{id}
        // =========================================================
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<AssignmentDto>> GetById(Guid id)
        {
            var assignment =
                await _assignmentRepository.GetByIdAsync(id);

            if (assignment == null)
                return NotFound();

            return Ok(MapToDto(assignment));
        }

        // =========================================================
        // GET: api/Assignment/staff/{staffId}
        // =========================================================
        [HttpGet("staff/{staffId:guid}")]
        public async Task<ActionResult<IEnumerable<AssignmentDto>>> GetByStaffId(
            Guid staffId)
        {
            var assignments =
                await _assignmentRepository.GetByStaffIdAsync(staffId);

            var result = assignments.Select(MapToDto);

            return Ok(result);
        }

        // =========================================================
        // GET: api/Assignment/class/{classId}
        // =========================================================
        [HttpGet("class/{classId:guid}")]
        public async Task<ActionResult<IEnumerable<AssignmentDto>>> GetByClassId(
            Guid classId)
        {
            var assignments =
                await _assignmentRepository.GetByClassIdAsync(classId);

            var result = assignments.Select(MapToDto);

            return Ok(result);
        }

        // =========================================================
        // POST: api/Assignment
        // =========================================================
        [Authorize(Roles = "ADMIN,Admin")]
        [HttpPost]
        public async Task<ActionResult<AssignmentDto>> Create(
            CreateAssignmentRequest request)
        {
            var staff =
                await _staffRepository.GetByIdAsync(request.StaffId);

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
                    null);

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

            await _assignmentRepository.AddAsync(assignment);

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
            UpdateAssignmentRequest request)
        {
            var assignment =
                await _assignmentRepository.GetByIdAsync(id);

            if (assignment == null)
                return NotFound();

            var staff =
                await _staffRepository.GetByIdAsync(request.StaffId);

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
                    id);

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

            await _assignmentRepository.UpdateAsync(assignment);

            return NoContent();
        }

        // =========================================================
        // DELETE: api/Assignment/{id}
        // =========================================================
        [Authorize(Roles = "ADMIN,Admin")]
        [HttpDelete("{id:guid}")]
        public async Task<ActionResult> Delete(Guid id)
        {
            var assignment =
                await _assignmentRepository.GetByIdAsync(id);

            if (assignment == null)
                return NotFound();

            await _assignmentRepository.DeleteAsync(assignment);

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
