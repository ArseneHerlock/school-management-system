using StaffService.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace StaffService.Domain.Entities
{
    public class Assignment
    {
        public Guid AssignmentId { get; set; }

        public Guid StaffId { get; set; }
        public Guid ClassId { get; set; }

        public AssignmentRole Role { get; set; }

        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }

        public Staff Staff { get; set; } = null!;
    }
}
