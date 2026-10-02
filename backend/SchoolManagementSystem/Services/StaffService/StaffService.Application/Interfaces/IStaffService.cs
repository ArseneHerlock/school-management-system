using StaffService.Application.DTOs.Staff;
using StaffService.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Application.Interfaces
{
    public interface IStaffService
    {
        Task<IEnumerable<StaffDto>> GetAllAsync();

        Task<StaffDto?> GetByIdAsync(Guid id);

        Task<StaffDto> CreateAsync(StaffDto dto);

        Task<StaffDto> UpdateAsync(Guid id, StaffDto dto);

        Task DeleteAsync(Guid id);

        Task ChangeStatusAsync(Guid id, StaffStatus status);
    }
}
