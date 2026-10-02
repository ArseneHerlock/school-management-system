using System;

namespace AttendanceService.Domain.Entities
{
    public class DiemDanh
    {
        public Guid Id { get; set; }
        public Guid HocSinhId { get; set; }
        public DateTime Ngay { get; set; }
        public string TrangThai { get; set; } = string.Empty;
        
        // Dùng TimeSpan để lưu giờ (Time)
        public TimeSpan? GioDen { get; set; }
        public TimeSpan? GioVe { get; set; }
        
        // Navigation property (Tùy chọn)
        public HocSinh? HocSinh { get; set; }
    }
}
