using HealthService.Application.DTOs;
using HealthService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Queries
{
    /// <summary>
    /// Tính BMI và phân loại theo chuẩn WHO cho nhiều học sinh trong cùng một ngày đo.
    ///
    /// Bảng phân loại BMI (WHO):
    ///   BMI &lt; 18.5            → Cân nặng thấp (gầy)
    ///   18.5 ≤ BMI ≤ 24.9    → Bình thường
    ///   25.0 ≤ BMI ≤ 29.9    → Tiền béo phì (Thừa cân)
    ///   30.0 ≤ BMI ≤ 34.9    → Béo phì độ I
    ///   35.0 ≤ BMI ≤ 39.9    → Béo phì độ II
    ///   BMI ≥ 40             → Béo phì độ III
    /// </summary>
    public class GetBmiCaLopQuery : IRequest<BmiCaLopDto>
    {
        public List<Guid> HocSinhIds { get; set; } = new();
        public DateTime NgayDo { get; set; } = DateTime.UtcNow;
    }

    public class GetBmiCaLopQueryHandler : IRequestHandler<GetBmiCaLopQuery, BmiCaLopDto>
    {
        private readonly IHealthDbContext _ctx;
        public GetBmiCaLopQueryHandler(IHealthDbContext ctx) => _ctx = ctx;

        public async Task<BmiCaLopDto> Handle(GetBmiCaLopQuery request, CancellationToken cancellationToken)
        {
            var ngay = DateTime.SpecifyKind(request.NgayDo.Date, DateTimeKind.Utc);

            // Lấy bản ghi có đủ cân nặng + chiều cao (> 0 để tránh chia cho 0)
            var records = await _ctx.ChiSoSucKhoes
                .AsNoTracking()
                .Where(c => request.HocSinhIds.Contains(c.HocSinhId)
                         && c.NgayDo == ngay
                         && c.CanNang.HasValue
                         && c.CanNang > 0
                         && c.ChieuCao.HasValue
                         && c.ChieuCao > 0)
                .ToListAsync(cancellationToken);

            var danhSach = records.Select(r =>
            {
                var canNang  = r.CanNang!.Value;
                var chieuCao = r.ChieuCao!.Value;

                // Bảo vệ tuyệt đối chia cho 0: chiều cao phải > 0
                if (chieuCao <= 0) return null;

                // BMI = cân nặng (kg) / (chiều cao (m))²
                var chieuCaoMet = chieuCao / 100m;
                if (chieuCaoMet <= 0) return null;

                var bmi = Math.Round(canNang / (chieuCaoMet * chieuCaoMet), 1);
                var (phanLoai, nhanHien) = XepLoaiBmi(bmi);

                return new BmiKetQuaDto
                {
                    HocSinhId        = r.HocSinhId,
                    CanNang          = canNang,
                    ChieuCao         = chieuCao,
                    Bmi              = bmi,
                    PhanLoai         = phanLoai,
                    PhanLoaiNhanHien = nhanHien
                };
            }).Where(d => d != null).Select(d => d!).ToList();

            return new BmiCaLopDto
            {
                NgayDo           = ngay,
                TongSo           = danhSach.Count,
                DanhSach         = danhSach,
                SoCanNangThap    = danhSach.Count(d => d.PhanLoai == "CAN_NANG_THAP"),
                SoBinhThuong     = danhSach.Count(d => d.PhanLoai == "BINH_THUONG"),
                SoThuaCan        = danhSach.Count(d => d.PhanLoai == "TIEN_BEO_PHI"),
                SoBeoPhiCacLoai  = danhSach.Count(d => d.PhanLoai.StartsWith("BEO_PHI"))
            };
        }

        /// <summary>Phân loại BMI theo chuẩn WHO</summary>
        private static (string code, string label) XepLoaiBmi(decimal bmi)
        {
            if (bmi < 18.5m)       return ("CAN_NANG_THAP", "Cân nặng thấp (gầy)");
            if (bmi < 25.0m)       return ("BINH_THUONG",   "Bình thường");
            if (bmi < 30.0m)       return ("TIEN_BEO_PHI",  "Tiền béo phì (Thừa cân)");
            if (bmi < 35.0m)       return ("BEO_PHI_DO_I",  "Béo phì độ I");
            if (bmi < 40.0m)       return ("BEO_PHI_DO_II", "Béo phì độ II");
            return                        ("BEO_PHI_DO_III", "Béo phì độ III");
        }
    }
}
