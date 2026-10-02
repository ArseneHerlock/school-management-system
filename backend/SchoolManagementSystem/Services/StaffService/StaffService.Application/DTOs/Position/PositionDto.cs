using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Application.DTOs.Position
{
    public class PositionDto
    {
        public Guid PositionId { get; set; }

        public string PositionCode { get; set; } = null!;

        public string PositionName { get; set; } = null!;

        public string? Description { get; set; }

        public bool IsActive { get; set; }
    }
}
