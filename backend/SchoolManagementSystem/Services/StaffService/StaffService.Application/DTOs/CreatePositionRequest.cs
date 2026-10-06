using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Application.DTOs.Position
{
    public class CreatePositionRequest
    {
        public string PositionCode { get; set; } = null!;

        public string PositionName { get; set; } = null!;

        public string? Description { get; set; }
    }
}
