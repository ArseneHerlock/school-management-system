using HealthService.Application.DTOs;
using HealthService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Queries
{
    /// <summary>
    /// Phân nhóm FCM (Fuzzy C-Means đơn giản hóa bằng ±0.5 độ lệch chuẩn) theo cân nặng.
    /// - Nhóm THẤP : cân nặng < trung bình - 0.5 * độ lệch chuẩn
    /// - Nhóm BÌNH THƯỜNG: trong khoảng ±0.5 độ lệch chuẩn
    /// - Nhóm CAO : cân nặng > trung bình + 0.5 * độ lệch chuẩn
    /// </summary>
    public class GetPhanNhomFcmQuery : IRequest<FcmPhanNhomDto>
    {
        public List<Guid> HocSinhIds { get; set; } = new();
        public DateTime NgayDo { get; set; } = DateTime.UtcNow;
    }

    public class GetPhanNhomFcmQueryHandler : IRequestHandler<GetPhanNhomFcmQuery, FcmPhanNhomDto>
    {
        private readonly IHealthDbContext _ctx;
        public GetPhanNhomFcmQueryHandler(IHealthDbContext ctx) => _ctx = ctx;

        public async Task<FcmPhanNhomDto> Handle(GetPhanNhomFcmQuery request, CancellationToken cancellationToken)
        {
            var ngay = request.NgayDo.Date;
            var records = await _ctx.ChiSoSucKhoes
                .Where(c => request.HocSinhIds.Contains(c.HocSinhId) && c.NgayDo == ngay && c.CanNang.HasValue)
                .ToListAsync(cancellationToken);

            if (!records.Any())
                return new FcmPhanNhomDto();

            var weights = records.Select(r => (decimal)r.CanNang!.Value).ToList();
            var avg = weights.Average();
            var std = (decimal)Math.Sqrt(weights.Select(w => Math.Pow((double)(w - avg), 2)).Average());

            var result = new FcmPhanNhomDto
            {
                TrungBinhCanNang = Math.Round(avg, 1),
                DoLechChuan = Math.Round(std, 1)
            };

            foreach (var r in records)
            {
                var w = r.CanNang!.Value;
                var nhom = w < avg - 0.5m * std ? "THAP"
                         : w > avg + 0.5m * std ? "CAO"
                         : "BINH_THUONG";
                var dto = new FcmHocSinhDto { HocSinhId = r.HocSinhId, CanNang = w, NhomFcm = nhom };
                if (nhom == "THAP") result.NhomThap.Add(dto);
                else if (nhom == "CAO") result.NhomCao.Add(dto);
                else result.NhomBinhThuong.Add(dto);
            }
            return result;
        }
    }
}
