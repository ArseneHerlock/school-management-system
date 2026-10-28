namespace HealthService.Domain.Entities
{
    /// <summary>
    /// Bảng ghi chỉ số sức khỏe của một học sinh tại một thời điểm đo
    /// Đánh giá phát triển theo chuẩn WHO (0 - 5 tuổi): HAZ, WAZ, WHZ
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

        // Chỉ số chuẩn hóa WHO dành cho trẻ 0 - 5 tuổi (0 - 60 tháng)
        public int? ThangTuoi { get; set; }
        public decimal? Haz { get; set; }
        public decimal? Waz { get; set; }
        public decimal? Whz { get; set; }
        public string? KetLuanHaz { get; set; }
        public string? KetLuanWaz { get; set; }
        public string? KetLuanWhz { get; set; }
        public string? KetLuanTongThe { get; set; }
        public string? TrangThaiTheTrang { get; set; }
    }
}
