using System;
using System.Collections.Generic;
using HealthService.Application.Common.WhoStandards;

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

        // Bổ sung để Backend tự động tính toán Z-Score theo chuẩn WHO
        public DateTime? NgaySinh { get; set; }
        public string? GioiTinh { get; set; } // "Nam" hoặc "Nữ"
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

        // Các chỉ số & Kết luận theo chuẩn WHO (0 - 5 tuổi)
        public int? ThangTuoi { get; set; }
        public decimal? Haz { get; set; }
        public decimal? Waz { get; set; }
        public decimal? Whz { get; set; }
        public string? KetLuanHaz { get; set; }
        public string? KetLuanWaz { get; set; }
        public string? KetLuanWhz { get; set; }
        public string? KetLuanTongThe { get; set; }
        public string? TrangThaiTheTrang { get; set; }
        public bool CanCanThiep { get; set; }
        public string? LoiKhuyen { get; set; }
    }

    /// <summary>
    /// DTO Biểu đồ phát triển xuyên suốt của một học sinh so với đường cong chuẩn WHO
    /// </summary>
    public class BieuDoTangTruongDto
    {
        public Guid HocSinhId { get; set; }
        public string TenHocSinh { get; set; } = string.Empty;
        public DateTime? NgaySinh { get; set; }
        public string GioiTinh { get; set; } = "Nam";
        public int ThangTuoiHienTai { get; set; }

        // Đường chuẩn WHO tham chiếu
        public List<WhoChartCurvePoint> HazCurve { get; set; } = new();
        public List<WhoChartCurvePoint> WazCurve { get; set; } = new();
        public List<WhoChartCurvePoint> WhzCurve { get; set; } = new();

        // Chuỗi dữ liệu thực tế của bé qua các lần đo (sắp xếp tăng dần theo thời gian)
        public List<ChiSoSucKhoeDto> LichSuDo { get; set; } = new();

        // Đợt đo mới nhất
        public ChiSoSucKhoeDto? LanDoMoiNhat { get; set; }
    }

    /// <summary>
    /// Thống kê thể trạng toàn trường / lớp theo chuẩn WHO cho Admin và Giáo viên
    /// </summary>
    public class ThongKeTheTrangLopDto
    {
        public int TongSoHocSinh { get; set; }
        public int SoDaDo { get; set; }
        public int SoChuaDo { get; set; }

        // Phân loại WHO
        public int SoBinhThuong { get; set; }
        public int SoThapCoi { get; set; }        // HAZ < -2SD
        public int SoNheCan { get; set; }         // WAZ < -2SD
        public int SoGayCom { get; set; }         // WHZ < -2SD
        public int SoNguyCoThuaCan { get; set; }  // +1SD < WHZ <= +2SD
        public int SoThuaCan { get; set; }        // +2SD < WHZ <= +3SD
        public int SoBeoPhi { get; set; }         // WHZ > +3SD

        // Danh sách học sinh cần nhà trường / giáo viên can thiệp dinh dưỡng
        public List<ChiSoSucKhoeDto> DanhSachCanCanThiep { get; set; } = new();
    }

    // Kết quả phân loại BMI theo chuẩn WHO (giữ lại tương thích API cũ)
    public class BmiKetQuaDto
    {
        public Guid HocSinhId { get; set; }
        public decimal CanNang { get; set; }
        public decimal ChieuCao { get; set; }
        public decimal Bmi { get; set; }
        public string PhanLoai { get; set; } = string.Empty;
        public string PhanLoaiNhanHien { get; set; } = string.Empty;
    }

    public class BmiCaLopDto
    {
        public DateTime NgayDo { get; set; }
        public int TongSo { get; set; }
        public List<BmiKetQuaDto> DanhSach { get; set; } = new();
        public int SoCanNangThap { get; set; }
        public int SoBinhThuong { get; set; }
        public int SoThuaCan { get; set; }
        public int SoBeoPhiCacLoai { get; set; }
    }
}
