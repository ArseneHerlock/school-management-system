namespace HealthService.Domain.Entities
{
    /// <summary>
    /// Bảng ghi chỉ số sức khỏe của một học sinh tại một thời điểm đo
    /// </summary>
    public class ChiSoSucKhoe
    {
        public Guid Id { get; set; }
        public Guid HocSinhId { get; set; }       // FK tham chiếu sang AttendanceService/StudentService
        public DateTime NgayDo { get; set; }       // Ngày đo
        public decimal? CanNang { get; set; }      // kg
        public decimal? ChieuCao { get; set; }     // cm
        public decimal? VongDau { get; set; }      // cm
        public decimal? VongNguc { get; set; }     // cm
        public string? GhiChu { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
