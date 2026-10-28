using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HealthService.Application.Commands;
using HealthService.Application.DTOs;
using HealthService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Common.WhoStandards
{
    /// <summary>
    /// Lấy dữ liệu biểu đồ đường cong tăng trưởng xuyên suốt quá trình học của trẻ so với chuẩn WHO
    /// Dành cho Phụ huynh xem con mình và Admin xem từng trẻ
    /// </summary>
    public class GetBieuDoTangTruongQuery : IRequest<BieuDoTangTruongDto>
    {
        public Guid HocSinhId { get; set; }
        public string? TenHocSinh { get; set; }
        public DateTime? NgaySinh { get; set; }
        public string? GioiTinh { get; set; } // "Nam" hoặc "Nữ"
    }

    public class GetBieuDoTangTruongQueryHandler : IRequestHandler<GetBieuDoTangTruongQuery, BieuDoTangTruongDto>
    {
        private readonly IHealthDbContext _ctx;
        public GetBieuDoTangTruongQueryHandler(IHealthDbContext ctx) => _ctx = ctx;

        public async Task<BieuDoTangTruongDto> Handle(GetBieuDoTangTruongQuery request, CancellationToken cancellationToken)
        {
            var isMale = WhoGrowthStandardsService.IsMale(request.GioiTinh);

            // Lấy toàn bộ lịch sử đo của trẻ, sắp xếp theo ngày tăng dần để vẽ biểu đồ đường liên tục
            var records = await _ctx.ChiSoSucKhoes
                .AsNoTracking()
                .Where(c => c.HocSinhId == request.HocSinhId)
                .OrderBy(c => c.NgayDo)
                .ToListAsync(cancellationToken);

            var lichSuDo = records.Select(r =>
            {
                // Đảm bảo có tính toán WHO chuẩn xác với ngày sinh và giới tính nếu có
                WhoEvaluationResult? eval = null;
                if (r.CanNang.HasValue && r.CanNang > 0 && r.ChieuCao.HasValue && r.ChieuCao > 0)
                {
                    eval = WhoGrowthStandardsService.Evaluate(
                        r.CanNang.Value,
                        r.ChieuCao.Value,
                        r.NgayDo,
                        request.NgaySinh,
                        request.GioiTinh
                    );
                }
                return NhapChiSoCommandHandler.ToDto(r, eval);
            }).ToList();

            var lanDoMoiNhat = lichSuDo.LastOrDefault();
            var thangTuoiHienTai = request.NgaySinh.HasValue
                ? WhoGrowthStandardsService.CalculateAgeInMonths(request.NgaySinh.Value, DateTime.UtcNow)
                : (lanDoMoiNhat?.ThangTuoi ?? 48);

            return new BieuDoTangTruongDto
            {
                HocSinhId = request.HocSinhId,
                TenHocSinh = request.TenHocSinh ?? string.Empty,
                NgaySinh = request.NgaySinh,
                GioiTinh = isMale ? "Nam" : "Nữ",
                ThangTuoiHienTai = thangTuoiHienTai,
                HazCurve = WhoGrowthStandardsService.GetHazReferenceCurve(isMale),
                WazCurve = WhoGrowthStandardsService.GetWazReferenceCurve(isMale),
                WhzCurve = WhoGrowthStandardsService.GetWhzReferenceCurve(isMale),
                LichSuDo = lichSuDo,
                LanDoMoiNhat = lanDoMoiNhat
            };
        }
    }
}
