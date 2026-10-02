using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Domain.Entities
{
    public class Position
    {
        public Guid PositionId { get; set; }

        public string PositionCode { get; set; } = null!;
        public string PositionName { get; set; } = null!;
        public string? Description { get; set; }

        public bool IsActive { get; set; }

        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }

        public ICollection<Staff> Staff { get; set; } = new List<Staff>();
    }
}
