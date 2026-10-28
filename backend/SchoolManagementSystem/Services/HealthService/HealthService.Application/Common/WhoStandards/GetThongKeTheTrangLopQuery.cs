using System;
using System.Collections.Generic;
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
    /// Thống kê tổng quan thể trạng theo chuẩn WHO cho toàn trường / lớp học
    /// </summary>
    public class GetThongKeTheTrangLopQuery : IRequest<ThongKeTheTrangLopDto>
    {
        public List<Guid> HocSinhIds { get; set; } = new();
        public DateTime? NgayDo { get; set; }
    }

    public class GetThongKeTheTrangLopQueryHandler : IRequestHandler<GetThongKeTheTrangLopQuery, ThongKeTheTrangLopDto>
    {
        private readonly IHealthDbContext _ctx;
        public GetThongKeTheTrangLopQueryHandler(IHealthDbContext ctx) => _ctx = ctx;

        public async Task<ThongKeTheTrangLopDto> Handle(GetThongKeTheTrangLopQuery request, CancellationToken cancellationToken)
        {
            var query = _ctx.ChiSoSucKhoes.AsNoTracking().AsQueryable();

            if (request.HocSinhIds.Count > 0)
            {
                query = query.Where(c => request.HocSinhIds.Contains(c.HocSinhId));
            }

            if (request.NgayDo.HasValue)
            {
                var utc = DateTime.SpecifyKind(request.NgayDo.Value.Date, DateTimeKind.Utc);
                query = query.Where(c => c.NgayDo == utc);
            }

            var allRecords = await query.ToListAsync(cancellationToken);

            // Nhóm theo từng học sinh để lấy bản ghi đo mới nhất
            var latestRecords = allRecords
                .GroupBy(r => r.HocSinhId)
                .Select(g => g.OrderByDescending(x => x.NgayDo).First())
                .Select(r => NhapChiSoCommandHandler.ToDto(r))
                .ToList();

            var tongSo = request.HocSinhIds.Count > 0 ? request.HocSinhIds.Count : latestRecords.Count;
            var soDaDo = latestRecords.Count(r => r.CanNang.HasValue && r.ChieuCao.HasValue && r.CanNang > 0 && r.ChieuCao > 0);
            var soChuaDo = Math.Max(0, tongSo - soDaDo);

            var validRecords = latestRecords.Where(r => r.CanNang.HasValue && r.ChieuCao.HasValue && r.CanNang > 0 && r.ChieuCao > 0).ToList();

            var soThapCoi = validRecords.Count(r => r.Haz.HasValue && r.Haz < -2m);
            var soNheCan = validRecords.Count(r => r.Waz.HasValue && r.Waz < -2m);
            var soGayCom = validRecords.Count(r => r.Whz.HasValue && r.Whz < -2m);
            var soNguyCoThuaCan = validRecords.Count(r => r.Whz.HasValue && r.Whz > 1m && r.Whz <= 2m);
            var soThuaCan = validRecords.Count(r => r.Whz.HasValue && r.Whz > 2m && r.Whz <= 3m);
            var soBeoPhi = validRecords.Count(r => r.Whz.HasValue && r.Whz > 3m);
            var soBinhThuong = validRecords.Count(r =>
                (!r.Haz.HasValue || r.Haz >= -2m) &&
                (!r.Waz.HasValue || r.Waz >= -2m) &&
                (!r.Whz.HasValue || (r.Whz >= -2m && r.Whz <= 1m))
            );

            var danhSachCanCanThiep = validRecords.Where(r => r.CanCanThiep).ToList();

            return new ThongKeTheTrangLopDto
            {
                TongSoHocSinh = tongSo,
                SoDaDo = soDaDo,
                SoChuaDo = soChuaDo,
                SoBinhThuong = soBinhThuong,
                SoThapCoi = soThapCoi,
                SoNheCan = soNheCan,
                SoGayCom = soGayCom,
                SoNguyCoThuaCan = soNguyCoThuaCan,
                SoThuaCan = soThuaCan,
                SoBeoPhi = soBeoPhi,
                DanhSachCanCanThiep = danhSachCanCanThiep
            };
        }
    }
}
