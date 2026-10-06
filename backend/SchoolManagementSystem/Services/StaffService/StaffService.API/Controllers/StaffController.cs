using Microsoft.AspNetCore.Authorization;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using StaffService.Application.DTOs.Staff;
using StaffService.Application.Interfaces;
using StaffService.Domain.Entities;
using StaffService.Domain.Enums;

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

        public StaffController(
            IStaffRepository staffRepository,
            IValidator<CreateStaffRequest> createValidator,
            IValidator<UpdateStaffRequest> updateValidator)
        {
            _staffRepository = staffRepository;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<StaffDto>>> GetAll()
        {
            var staffList = await _staffRepository.GetAllAsync();

            var result = staffList.Select(MapToDto);

            return Ok(result);
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<StaffDto>> GetById(Guid id)
        {
            var staff = await _staffRepository.GetByIdAsync(id);

            if (staff == null)
                return NotFound();

            return Ok(MapToDto(staff));
        }

        [Authorize(Roles = "ADMIN")]
        [HttpPost]
        public async Task<ActionResult<StaffDto>> Create(
            CreateStaffRequest request)
        {
            var validationResult =
                await _createValidator.ValidateAsync(request);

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

            if (await _staffRepository.ExistsByStaffCodeAsync(request.StaffCode))
                return Conflict("StaffCode already exists.");

            if (await _staffRepository.ExistsByNationalIdAsync(request.NationalId))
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
                ProfessionalQualification = request.ProfessionalQualification,
                Major = request.Major,
                Status = StaffStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            await _staffRepository.AddAsync(staff);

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
            UpdateStaffRequest request)
        {
            var validationResult =
                await _updateValidator.ValidateAsync(request);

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

            var staff = await _staffRepository.GetByIdAsync(id);

            if (staff == null)
                return NotFound();

            if (staff.StaffCode != request.StaffCode &&
                await _staffRepository.ExistsByStaffCodeAsync(request.StaffCode))
            {
                return Conflict("StaffCode already exists.");
            }

            if (staff.NationalId != request.NationalId &&
                await _staffRepository.ExistsByNationalIdAsync(request.NationalId))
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
                request.ProfessionalQualification;
            staff.Major = request.Major;
            staff.UpdatedAt = DateTimeOffset.UtcNow;

            await _staffRepository.UpdateAsync(staff);

            return NoContent();
        }

        [Authorize(Roles = "ADMIN")]
        [HttpDelete("{id:guid}")]
        public async Task<ActionResult> Delete(Guid id)
        {
            var staff = await _staffRepository.GetByIdAsync(id);

            if (staff == null)
                return NotFound();

            await _staffRepository.DeleteAsync(staff);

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
