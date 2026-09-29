namespace HealthService.Application.DTOs
{
    public class NhapChiSoDto
    {
        public Guid HocSinhId { get; set; }
        public DateTime NgayDo { get; set; } = DateTime.UtcNow;
        public decimal? CanNang { get; set; }
        public decimal? ChieuCao { get; set; }
        public decimal? VongDau { get; set; }
        public decimal? VongNguc { get; set; }
        public string? GhiChu { get; set; }
    }

    public class ChiSoSucKhoeDto
    {
        public Guid Id { get; set; }
        public Guid HocSinhId { get; set; }
        public DateTime NgayDo { get; set; }
        public decimal? CanNang { get; set; }
        public decimal? ChieuCao { get; set; }
        public decimal? VongDau { get; set; }
        public decimal? VongNguc { get; set; }
        public string? GhiChu { get; set; }
    }

    // Kết quả phân nhóm FCM (Fuzzy C-Means đơn giản hóa bằng độ lệch chuẩn)
    public class FcmPhanNhomDto
    {
        public decimal TrungBinhCanNang { get; set; }
        public decimal DoLechChuan { get; set; }
        public List<FcmHocSinhDto> NhomThap { get; set; } = new();
        public List<FcmHocSinhDto> NhomBinhThuong { get; set; } = new();
        public List<FcmHocSinhDto> NhomCao { get; set; } = new();
    }

    public class FcmHocSinhDto
    {
        public Guid HocSinhId { get; set; }
        public decimal CanNang { get; set; }
        public string NhomFcm { get; set; } = string.Empty; // "THAP" | "BINH_THUONG" | "CAO"
    }
}
