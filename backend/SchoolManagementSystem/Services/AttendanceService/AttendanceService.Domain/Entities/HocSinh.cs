using System;

namespace AttendanceService.Domain.Entities
{
    public class HocSinh
    {
        public Guid Id { get; set; }
        public string TenHocSinh { get; set; } = string.Empty;
        public DateTime NgaySinh { get; set; }
        public string GioiTinh { get; set; } = string.Empty;
        public string DiaChi { get; set; } = string.Empty;
        public Guid LopId { get; set; }
        public string TrangThaiHoc { get; set; } = string.Empty;
    }
}
