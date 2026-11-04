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
                        request.GioiTinh,
                        r.ThangTuoi
                    );
                }
                return NhapChiSoCommandHandler.ToDto(r, eval);
            }).ToList();

            var lanDoMoiNhat = lichSuDo.LastOrDefault();
            var thangTuoiHienTai = request.NgaySinh.HasValue
                ? WhoGrowthStandardsService.CalculateAgeInMonths(request.NgaySinh.Value, DateTime.UtcNow)
                : (lanDoMoiNhat?.ThangTuoi ?? 48);

            var hazTable = isMale ? WhoTables.HazBoys : WhoTables.HazGirls;
            var wazTable = isMale ? WhoTables.WazBoys : WhoTables.WazGirls;
            var whzTable = isMale ? WhoTables.WhzBoys : WhoTables.WhzGirls;

            // Xây dựng sẵn dữ liệu tích hợp cho Frontend vẽ LineChart trực tiếp không cần tính toán
            var hazChartData = BuildHazChartData(hazTable, lichSuDo);
            var wazChartData = BuildWazChartData(wazTable, lichSuDo);
            var whzChartData = BuildWhzChartData(whzTable, lichSuDo);

            // Đánh giá xu hướng tiến triển qua các lần đo
            string xuHuong = "neutral";
            string nhanXet = "Cần ít nhất 2 đợt đo định kỳ để đánh giá xu hướng tiến triển thể trạng của bé.";
            if (lichSuDo.Count >= 2)
            {
                var prev = lichSuDo[lichSuDo.Count - 2];
                var curr = lichSuDo[lichSuDo.Count - 1];
                var hDiff = (curr.ChieuCao ?? 0) - (prev.ChieuCao ?? 0);
                var wDiff = (curr.CanNang ?? 0) - (prev.CanNang ?? 0);

                if (hDiff >= 0 && wDiff > 0)
                {
                    xuHuong = "up";
                    nhanXet = $"Đang tăng trưởng rất tốt (+{wDiff:F1} kg, +{hDiff:F1} cm so với lần đo trước).";
                }
                else if (wDiff < 0)
                {
                    xuHuong = "down";
                    nhanXet = $"Cân nặng có dấu hiệu sụt ({wDiff:F1} kg so với lần đo trước). Cần chú ý bồi dưỡng dinh dưỡng.";
                }
                else
                {
                    xuHuong = "flat";
                    nhanXet = "Các chỉ số thể trạng đang chững lại / đi ngang. Tiếp tục theo dõi sát chế độ sinh hoạt.";
                }
            }

            return new BieuDoTangTruongDto
            {
                HocSinhId = request.HocSinhId,
                TenHocSinh = request.TenHocSinh ?? string.Empty,
                NgaySinh = request.NgaySinh,
                GioiTinh = isMale ? "Nam" : "Nữ",
                ThangTuoiHienTai = thangTuoiHienTai,
                HazChartData = hazChartData,
                WazChartData = wazChartData,
                WhzChartData = whzChartData,
                HazCurve = WhoGrowthStandardsService.GetHazReferenceCurve(isMale),
                WazCurve = WhoGrowthStandardsService.GetWazReferenceCurve(isMale),
                WhzCurve = WhoGrowthStandardsService.GetWhzReferenceCurve(isMale),
                LichSuDo = lichSuDo,
                LanDoMoiNhat = lanDoMoiNhat,
                XuHuongPhatTrien = xuHuong,
                NhanXetXuHuong = nhanXet
            };
        }

        private static List<WhoChartPointDto> BuildHazChartData(
            SortedDictionary<decimal, WhoPoint> baseTable,
            List<ChiSoSucKhoeDto> records)
        {
            var result = baseTable.Select(kv => new WhoChartPointDto
            {
                X = kv.Key,
                Label = $"{kv.Key} tháng",
                SdNeg3 = kv.Value.SdNeg3,
                SdNeg2 = kv.Value.SdNeg2,
                SdNeg1 = kv.Value.SdNeg1,
                Median = kv.Value.Median,
                SdPos1 = kv.Value.SdPos1,
                SdPos2 = kv.Value.SdPos2,
                SdPos3 = kv.Value.SdPos3
            }).ToList();

            foreach (var r in records)
            {
                if (!r.ChieuCao.HasValue || r.ChieuCao.Value <= 0 || !r.ThangTuoi.HasValue) continue;
                var m = (decimal)r.ThangTuoi.Value;

                var existing = result.FirstOrDefault(p => p.X == m);
                if (existing != null)
                {
                    existing.BeThucTe = r.ChieuCao.Value;
                    existing.ZScore = r.Haz;
                    existing.PhanLoai = r.KetLuanHaz;
                    existing.NgayDo = r.NgayDo;
                }
                else
                {
                    var pt = WhoGrowthStandardsService.GetInterpolatedPoint(baseTable, m);
                    result.Add(new WhoChartPointDto
                    {
                        X = m,
                        Label = $"{m} tháng",
                        SdNeg3 = pt.SdNeg3,
                        SdNeg2 = pt.SdNeg2,
                        SdNeg1 = pt.SdNeg1,
                        Median = pt.Median,
                        SdPos1 = pt.SdPos1,
                        SdPos2 = pt.SdPos2,
                        SdPos3 = pt.SdPos3,
                        BeThucTe = r.ChieuCao.Value,
                        ZScore = r.Haz,
                        PhanLoai = r.KetLuanHaz,
                        NgayDo = r.NgayDo
                    });
                }
            }

            return result.OrderBy(p => p.X).ToList();
        }

        private static List<WhoChartPointDto> BuildWazChartData(
            SortedDictionary<decimal, WhoPoint> baseTable,
            List<ChiSoSucKhoeDto> records)
        {
            var result = baseTable.Select(kv => new WhoChartPointDto
            {
                X = kv.Key,
                Label = $"{kv.Key} tháng",
                SdNeg3 = kv.Value.SdNeg3,
                SdNeg2 = kv.Value.SdNeg2,
                SdNeg1 = kv.Value.SdNeg1,
                Median = kv.Value.Median,
                SdPos1 = kv.Value.SdPos1,
                SdPos2 = kv.Value.SdPos2,
                SdPos3 = kv.Value.SdPos3
            }).ToList();

            foreach (var r in records)
            {
                if (!r.CanNang.HasValue || r.CanNang.Value <= 0 || !r.ThangTuoi.HasValue) continue;
                var m = (decimal)r.ThangTuoi.Value;

                var existing = result.FirstOrDefault(p => p.X == m);
                if (existing != null)
                {
                    existing.BeThucTe = r.CanNang.Value;
                    existing.ZScore = r.Waz;
                    existing.PhanLoai = r.KetLuanWaz;
                    existing.NgayDo = r.NgayDo;
                }
                else
                {
                    var pt = WhoGrowthStandardsService.GetInterpolatedPoint(baseTable, m);
                    result.Add(new WhoChartPointDto
                    {
                        X = m,
                        Label = $"{m} tháng",
                        SdNeg3 = pt.SdNeg3,
                        SdNeg2 = pt.SdNeg2,
                        SdNeg1 = pt.SdNeg1,
                        Median = pt.Median,
                        SdPos1 = pt.SdPos1,
                        SdPos2 = pt.SdPos2,
                        SdPos3 = pt.SdPos3,
                        BeThucTe = r.CanNang.Value,
                        ZScore = r.Waz,
                        PhanLoai = r.KetLuanWaz,
                        NgayDo = r.NgayDo
                    });
                }
            }

            return result.OrderBy(p => p.X).ToList();
        }

        private static List<WhoChartPointDto> BuildWhzChartData(
            SortedDictionary<decimal, WhoPoint> baseTable,
            List<ChiSoSucKhoeDto> records)
        {
            var result = baseTable.Select(kv => new WhoChartPointDto
            {
                X = kv.Key,
                Label = $"{kv.Key} cm",
                SdNeg3 = kv.Value.SdNeg3,
                SdNeg2 = kv.Value.SdNeg2,
                SdNeg1 = kv.Value.SdNeg1,
                Median = kv.Value.Median,
                SdPos1 = kv.Value.SdPos1,
                SdPos2 = kv.Value.SdPos2,
                SdPos3 = kv.Value.SdPos3
            }).ToList();

            foreach (var r in records)
            {
                if (!r.CanNang.HasValue || !r.ChieuCao.HasValue || r.CanNang.Value <= 0 || r.ChieuCao.Value <= 0) continue;
                var h = Math.Round(r.ChieuCao.Value);

                var existing = result.FirstOrDefault(p => Math.Abs(p.X - h) <= 1);
                if (existing != null)
                {
                    existing.BeThucTe = r.CanNang.Value;
                    existing.ZScore = r.Whz;
                    existing.PhanLoai = r.KetLuanWhz;
                    existing.NgayDo = r.NgayDo;
                }
                else
                {
                    var pt = WhoGrowthStandardsService.GetInterpolatedPoint(baseTable, h);
                    result.Add(new WhoChartPointDto
                    {
                        X = h,
                        Label = $"{h} cm",
                        SdNeg3 = pt.SdNeg3,
                        SdNeg2 = pt.SdNeg2,
                        SdNeg1 = pt.SdNeg1,
                        Median = pt.Median,
                        SdPos1 = pt.SdPos1,
                        SdPos2 = pt.SdPos2,
                        SdPos3 = pt.SdPos3,
                        BeThucTe = r.CanNang.Value,
                        ZScore = r.Whz,
                        PhanLoai = r.KetLuanWhz,
                        NgayDo = r.NgayDo
                    });
                }
            }

            return result.OrderBy(p => p.X).ToList();
        }
    }
}
