namespace HealthService.Application.DTOs
{
    public class NhapChiSoDto
    {
        public Guid HocSinhId { get; set; }
        public DateTime NgayDo { get; set; } = DateTime.UtcNow;
        public decimal? CanNang { get; set; }   // kg
        public decimal? ChieuCao { get; set; }  // cm
        public decimal? VongDau { get; set; }   // cm
        public decimal? VongNguc { get; set; }  // cm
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

    // Kết quả phân loại BMI theo chuẩn WHO
    public class BmiKetQuaDto
    {
        public Guid HocSinhId { get; set; }
        public decimal CanNang { get; set; }            // kg
        public decimal ChieuCao { get; set; }           // cm
        public decimal Bmi { get; set; }                // kg/m²
        public string PhanLoai { get; set; } = string.Empty;
        // "CAN_NANG_THAP" | "BINH_THUONG" | "THUA_CAN" |
        // "TIEN_BEO_PHI" | "BEO_PHI_DO_I" | "BEO_PHI_DO_II" | "BEO_PHI_DO_III"
        public string PhanLoaiNhanHien { get; set; } = string.Empty; // tên hiển thị tiếng Việt
    }

    public class BmiCaLopDto
    {
        public DateTime NgayDo { get; set; }
        public int TongSo { get; set; }
        public List<BmiKetQuaDto> DanhSach { get; set; } = new();

        // Thống kê nhanh số bé theo từng nhóm
        public int SoCanNangThap { get; set; }
        public int SoBinhThuong { get; set; }
        public int SoThuaCan { get; set; }
        public int SoBeoPhiCacLoai { get; set; }
    }
}
