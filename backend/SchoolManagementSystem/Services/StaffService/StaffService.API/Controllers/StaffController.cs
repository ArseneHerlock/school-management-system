using Microsoft.AspNetCore.Authorization;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Messaging;
using StaffService.Application.DTOs.Staff;
using StaffService.Application.Interfaces;
using StaffService.Domain.Entities;
using StaffService.Domain.Enums;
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
    public class StaffController : ControllerBase
    {
        private readonly IStaffRepository _staffRepository;
        private readonly IValidator<CreateStaffRequest> _createValidator;
        private readonly IValidator<UpdateStaffRequest> _updateValidator;
        private readonly IRabbitMqEventPublisher _publisher;

        public StaffController(
            IStaffRepository staffRepository,
            IValidator<CreateStaffRequest> createValidator,
            IValidator<UpdateStaffRequest> updateValidator,
            IRabbitMqEventPublisher publisher)
        {
            _staffRepository = staffRepository;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
            _publisher = publisher;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<StaffDto>>> GetAll(
            [FromQuery] string? search = null,
            [FromQuery] Guid? positionId = null,
            [FromQuery] StaffStatus? status = null,
            [FromQuery] Gender? gender = null,
            [FromQuery] ContractType? contractType = null,
            CancellationToken ct = default)
        {
            var staffList = await _staffRepository.GetAllAsync(ct);
            var query = staffList.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(s =>
                    (s.FullName != null && s.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (s.StaffCode != null && s.StaffCode.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (s.Email != null && s.Email.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (s.PhoneNumber != null && s.PhoneNumber.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (s.NationalId != null && s.NationalId.Contains(term, StringComparison.OrdinalIgnoreCase)));
            }

            if (positionId.HasValue)
            {
                query = query.Where(s => s.PositionId == positionId.Value);
            }

            if (status.HasValue)
            {
                query = query.Where(s => s.Status == status.Value);
            }

            if (gender.HasValue)
            {
                query = query.Where(s => s.Gender == gender.Value);
            }

            if (contractType.HasValue)
            {
                query = query.Where(s => s.ContractType == contractType.Value);
            }

            var result = query.Select(MapToDto);
            return Ok(result);
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<StaffDto>> GetById(Guid id, CancellationToken ct = default)
        {
            var staff = await _staffRepository.GetByIdAsync(id, ct);

            if (staff == null)
                return NotFound();

            return Ok(MapToDto(staff));
        }

        [HttpGet("user/{userId:guid}")]
        public async Task<ActionResult<StaffDto>> GetByUserId(Guid userId, CancellationToken ct = default)
        {
            var staff = await _staffRepository.GetByUserIdAsync(userId, ct);

            if (staff == null)
                return NotFound();

            return Ok(MapToDto(staff));
        }

        [HttpGet("code/{staffCode}")]
        public async Task<ActionResult<StaffDto>> GetByCode(string staffCode, CancellationToken ct = default)
        {
            var staff = await _staffRepository.GetByStaffCodeAsync(staffCode, ct);

            if (staff == null)
                return NotFound();

            return Ok(MapToDto(staff));
        }

        [Authorize(Roles = "ADMIN")]
        [HttpPost]
        public async Task<ActionResult<StaffDto>> Create(
            CreateStaffRequest request,
            CancellationToken ct = default)
        {
            var validationResult =
                await _createValidator.ValidateAsync(request, ct);

            if (!validationResult.IsValid)
            {
                var errors = validationResult
                    .Errors
                    .GroupBy(x => x.PropertyName)
                    .ToDictionary(
                        group => group.Key,
                        group => group
                            .Select(x => x.ErrorMessage)
                            .ToArray());

                var problemDetails = new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation failed.",
                    Instance = HttpContext.Request.Path
                };

                return BadRequest(problemDetails);
            }

            if (await _staffRepository.ExistsByStaffCodeAsync(request.StaffCode, ct))
                return Conflict("StaffCode already exists.");

            if (await _staffRepository.ExistsByNationalIdAsync(request.NationalId, ct))
                return Conflict("NationalId already exists.");

            var staff = new Staff
            {
                StaffId = Guid.NewGuid(),
                UserId = request.UserId,
                StaffCode = request.StaffCode,
                FullName = request.FullName,
                DateOfBirth = request.DateOfBirth,
                Gender = request.Gender,
                NationalId = request.NationalId,
                PhoneNumber = request.PhoneNumber,
                Email = request.Email,
                Address = request.Address,
                PositionId = request.PositionId,
                ContractType = request.ContractType,
                HireDate = request.HireDate,
                ProfessionalQualification = request.ProfessionalQualification ?? string.Empty,
                Major = request.Major ?? string.Empty,
                Status = StaffStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            await _staffRepository.AddAsync(staff, ct);

            await _publisher.PublishAsync("staff.created", new
            {
                staffId = staff.StaffId,
                userId = staff.UserId,
                staffCode = staff.StaffCode,
                fullName = staff.FullName,
                positionId = staff.PositionId,
                email = staff.Email,
                phoneNumber = staff.PhoneNumber,
                status = staff.Status.ToString()
            }, ct);

            var result = MapToDto(staff);

            return CreatedAtAction(
                nameof(GetById),
                new { id = staff.StaffId },
                result);
        }

        [Authorize(Roles = "ADMIN")]
        [HttpPut("{id:guid}")]
        public async Task<ActionResult> Update(
            Guid id,
            UpdateStaffRequest request,
            CancellationToken ct = default)
        {
            var validationResult =
                await _updateValidator.ValidateAsync(request, ct);

            if (!validationResult.IsValid)
            {
                var errors = validationResult
                    .Errors
                    .GroupBy(x => x.PropertyName)
                    .ToDictionary(
                        group => group.Key,
                        group => group
                            .Select(x => x.ErrorMessage)
                            .ToArray());

                var problemDetails = new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation failed.",
                    Instance = HttpContext.Request.Path
                };

                return BadRequest(problemDetails);
            }

            var staff = await _staffRepository.GetByIdAsync(id, ct);

            if (staff == null)
                return NotFound();

            if (staff.StaffCode != request.StaffCode &&
                await _staffRepository.ExistsByStaffCodeAsync(request.StaffCode, ct))
            {
                return Conflict("StaffCode already exists.");
            }

            if (staff.NationalId != request.NationalId &&
                await _staffRepository.ExistsByNationalIdAsync(request.NationalId, ct))
            {
                return Conflict("NationalId already exists.");
            }

            staff.UserId = request.UserId;
            staff.StaffCode = request.StaffCode;
            staff.FullName = request.FullName;
            staff.DateOfBirth = request.DateOfBirth;
            staff.Gender = request.Gender;
            staff.NationalId = request.NationalId;
            staff.PhoneNumber = request.PhoneNumber;
            staff.Email = request.Email;
            staff.Address = request.Address;
            staff.PositionId = request.PositionId;
            staff.ContractType = request.ContractType;
            staff.HireDate = request.HireDate;
            staff.ProfessionalQualification =
                request.ProfessionalQualification ?? string.Empty;
            staff.Major = request.Major ?? string.Empty;
            staff.UpdatedAt = DateTimeOffset.UtcNow;

            await _staffRepository.UpdateAsync(staff, ct);

            await _publisher.PublishAsync("staff.updated", new
            {
                staffId = staff.StaffId,
                userId = staff.UserId,
                staffCode = staff.StaffCode,
                fullName = staff.FullName,
                positionId = staff.PositionId,
                email = staff.Email,
                phoneNumber = staff.PhoneNumber,
                status = staff.Status.ToString()
            }, ct);

            return NoContent();
        }

        [Authorize(Roles = "ADMIN")]
        [HttpDelete("{id:guid}")]
        public async Task<ActionResult> Delete(Guid id, CancellationToken ct = default)
        {
            var staff = await _staffRepository.GetByIdAsync(id, ct);

            if (staff == null)
                return NotFound();

            await _staffRepository.DeleteAsync(staff, ct);

            await _publisher.PublishAsync("staff.deleted", new
            {
                staffId = id,
                userId = staff.UserId,
                staffCode = staff.StaffCode
            }, ct);

            return NoContent();
        }

        private static StaffDto MapToDto(Staff staff)
        {
            return new StaffDto
            {
                StaffId = staff.StaffId,
                UserId = staff.UserId,
                StaffCode = staff.StaffCode,
                FullName = staff.FullName,
                DateOfBirth = staff.DateOfBirth,
                Gender = staff.Gender,
                NationalId = staff.NationalId,
                PhoneNumber = staff.PhoneNumber,
                Email = staff.Email,
                Address = staff.Address,
                PositionId = staff.PositionId,
                ContractType = staff.ContractType,
                HireDate = staff.HireDate,
                ProfessionalQualification =
                    staff.ProfessionalQualification,
                Major = staff.Major,
                Status = staff.Status
            };
        }
    }
}
