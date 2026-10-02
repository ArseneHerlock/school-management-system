//using StaffService.Application.DTOs.Staff;
//using StaffService.Application.Interfaces;
//using StaffService.Domain.Entities;
//using StaffService.Domain.Enums;
//using System;
//using System.Collections.Generic;
//using System.Text;

//namespace StaffService.Application.Services
//{
//    public class StaffService : IStaffService
//    {
//        private readonly IStaffRepository _staffRepository;
//        private readonly IPositionRepository _positionRepository;

//        public StaffService(
//            IStaffRepository staffRepository,
//            IPositionRepository positionRepository)
//        {
//            _staffRepository = staffRepository;
//            _positionRepository = positionRepository;
//        }

//        public async Task<IEnumerable<StaffDto>> GetAllAsync()
//        {
//            var staffs = await _staffRepository.GetAllAsync();

//            return staffs.Select(MapToDto);
//        }

//        public async Task<StaffDto?> GetByIdAsync(Guid id)
//        {
//            var staff = await _staffRepository.GetByIdAsync(id);

//            return staff == null ? null : MapToDto(staff);
//        }

//        public async Task<StaffDto> CreateAsync(StaffDto dto)
//        {
//            if (await _staffRepository.ExistsByStaffCodeAsync(dto.StaffCode))
//            {
//                throw new InvalidOperationException(
//                    "StaffCode already exists.");
//            }

//            if (await _staffRepository.ExistsByNationalIdAsync(dto.NationalId))
//            {
//                throw new InvalidOperationException(
//                    "NationalId already exists.");
//            }

//            var position = await _positionRepository.GetByIdAsync(dto.PositionId);

//            if (position == null)
//            {
//                throw new KeyNotFoundException(
//                    "Position not found.");
//            }

//            if (!position.IsActive)
//            {
//                throw new InvalidOperationException(
//                    "Position is inactive.");
//            }

//            var staff = new Staff
//            {
//                StaffId = Guid.NewGuid(),
//                UserId = dto.UserId,
//                StaffCode = dto.StaffCode,
//                FullName = dto.FullName,
//                DateOfBirth = dto.DateOfBirth,
//                Gender = dto.Gender,
//                NationalId = dto.NationalId,
//                PhoneNumber = dto.PhoneNumber,
//                Email = dto.Email,
//                Address = dto.Address,
//                PositionId = dto.PositionId,
//                ContractType = dto.ContractType,
//                HireDate = dto.HireDate,
//                ProfessionalQualification = dto.ProfessionalQualification,
//                Major = dto.Major,
//                Status = StaffStatus.Active,
//                CreatedAt = DateTimeOffset.UtcNow,
//                UpdatedAt = DateTimeOffset.UtcNow
//            };

//            await _staffRepository.AddAsync(staff);

//            return MapToDto(staff);
//        }

//        public async Task<StaffDto> UpdateAsync(
//            Guid id,
//            StaffDto dto)
//        {
//            var staff = await _staffRepository.GetByIdAsync(id);

//            if (staff == null)
//            {
//                throw new KeyNotFoundException(
//                    "Staff not found.");
//            }

//            var position = await _positionRepository.GetByIdAsync(
//                dto.PositionId);

//            if (position == null)
//            {
//                throw new KeyNotFoundException(
//                    "Position not found.");
//            }

//            if (!position.IsActive)
//            {
//                throw new InvalidOperationException(
//                    "Position is inactive.");
//            }

//            if (staff.StaffCode != dto.StaffCode &&
//                await _staffRepository.ExistsByStaffCodeAsync(
//                    dto.StaffCode))
//            {
//                throw new InvalidOperationException(
//                    "StaffCode already exists.");
//            }

//            if (staff.NationalId != dto.NationalId &&
//                await _staffRepository.ExistsByNationalIdAsync(
//                    dto.NationalId))
//            {
//                throw new InvalidOperationException(
//                    "NationalId already exists.");
//            }

//            staff.UserId = dto.UserId;
//            staff.StaffCode = dto.StaffCode;
//            staff.FullName = dto.FullName;
//            staff.DateOfBirth = dto.DateOfBirth;
//            staff.Gender = dto.Gender;
//            staff.NationalId = dto.NationalId;
//            staff.PhoneNumber = dto.PhoneNumber;
//            staff.Email = dto.Email;
//            staff.Address = dto.Address;
//            staff.PositionId = dto.PositionId;
//            staff.ContractType = dto.ContractType;
//            staff.HireDate = dto.HireDate;
//            staff.ProfessionalQualification =
//                dto.ProfessionalQualification;
//            staff.Major = dto.Major;
//            staff.UpdatedAt = DateTimeOffset.UtcNow;

//            _staffRepository.Update(staff);

//            return MapToDto(staff);
//        }

//        public async Task DeleteAsync(Guid id)
//        {
//            var staff = await _staffRepository.GetByIdAsync(id);

//            if (staff == null)
//            {
//                throw new KeyNotFoundException(
//                    "Staff not found.");
//            }

//            _staffRepository.Delete(staff);
//        }

//        public async Task ChangeStatusAsync(
//            Guid id,
//            StaffStatus status)
//        {
//            var staff = await _staffRepository.GetByIdAsync(id);

//            if (staff == null)
//            {
//                throw new KeyNotFoundException(
//                    "Staff not found.");
//            }

//            staff.Status = status;
//            staff.UpdatedAt = DateTimeOffset.UtcNow;

//            _staffRepository.Update(staff);
//        }

//        private static StaffDto MapToDto(Staff staff)
//        {
//            return new StaffDto
//            {
//                StaffId = staff.StaffId,
//                UserId = staff.UserId,
//                StaffCode = staff.StaffCode,
//                FullName = staff.FullName,
//                DateOfBirth = staff.DateOfBirth,
//                Gender = staff.Gender,
//                NationalId = staff.NationalId,
//                PhoneNumber = staff.PhoneNumber,
//                Email = staff.Email,
//                Address = staff.Address,
//                PositionId = staff.PositionId,
//                ContractType = staff.ContractType,
//                HireDate = staff.HireDate,
//                ProfessionalQualification =
//                    staff.ProfessionalQualification,
//                Major = staff.Major,
//                Status = staff.Status,
//                CreatedAt = staff.CreatedAt,
//                UpdatedAt = staff.UpdatedAt
//            };
//        }
//    }
//}