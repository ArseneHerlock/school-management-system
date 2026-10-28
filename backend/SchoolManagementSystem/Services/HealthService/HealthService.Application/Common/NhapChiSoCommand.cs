using System;
using System.Threading;
using System.Threading.Tasks;
using HealthService.Application.Common.WhoStandards;
using HealthService.Application.DTOs;
using HealthService.Application.Interfaces;
using HealthService.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Commands
{
    /// <summary>
    /// Nhập hoặc cập nhật chỉ số sức khỏe cho một học sinh trong ngày đo.
    /// Toàn bộ tính toán Z-score và kết luận WHO được thực hiện tự động tại Backend.
    /// </summary>
    public class NhapChiSoCommand : IRequest<ChiSoSucKhoeDto>
    {
        public Guid HocSinhId { get; set; }
        public DateTime NgayDo { get; set; } = DateTime.UtcNow;
        public decimal? CanNang { get; set; }
        public decimal? ChieuCao { get; set; }
        public decimal? VongDau { get; set; }
        public decimal? VongNguc { get; set; }
        public string? GhiChu { get; set; }

        // Ngày sinh và giới tính học sinh (nếu client cung cấp)
        public DateTime? NgaySinh { get; set; }
        public string? GioiTinh { get; set; }
    }

    public class NhapChiSoCommandHandler : IRequestHandler<NhapChiSoCommand, ChiSoSucKhoeDto>
    {
        private readonly IHealthDbContext _context;
        public NhapChiSoCommandHandler(IHealthDbContext context) => _context = context;

        public async Task<ChiSoSucKhoeDto> Handle(NhapChiSoCommand request, CancellationToken cancellationToken)
        {
            var ngayDo = DateTime.SpecifyKind(request.NgayDo.Date, DateTimeKind.Utc);

            // Tính toán tự động theo chuẩn WHO nếu có cân nặng và chiều cao hợp lệ
            WhoEvaluationResult? who = null;
            if (request.CanNang.HasValue && request.CanNang > 0 && request.ChieuCao.HasValue && request.ChieuCao > 0)
            {
                who = WhoGrowthStandardsService.Evaluate(
                    request.CanNang.Value,
                    request.ChieuCao.Value,
                    ngayDo,
                    request.NgaySinh,
                    request.GioiTinh
                );
            }

            // Upsert: tìm bản ghi cùng học sinh và ngày đo
            var existing = await _context.ChiSoSucKhoes
                .FirstOrDefaultAsync(c => c.HocSinhId == request.HocSinhId && c.NgayDo == ngayDo, cancellationToken);

            if (existing != null)
            {
                if (request.CanNang.HasValue)  existing.CanNang  = request.CanNang;
                if (request.ChieuCao.HasValue) existing.ChieuCao = request.ChieuCao;
                if (request.VongDau.HasValue)  existing.VongDau  = request.VongDau;
                if (request.VongNguc.HasValue) existing.VongNguc = request.VongNguc;
                if (request.GhiChu != null)    existing.GhiChu   = request.GhiChu;

                if (who != null)
                {
                    existing.ThangTuoi = who.ThangTuoi;
                    existing.Haz = who.Haz;
                    existing.Waz = who.Waz;
                    existing.Whz = who.Whz;
                    existing.KetLuanHaz = who.KetLuanHaz;
                    existing.KetLuanWaz = who.KetLuanWaz;
                    existing.KetLuanWhz = who.KetLuanWhz;
                    existing.KetLuanTongThe = who.KetLuanTongThe;
                    existing.TrangThaiTheTrang = who.TrangThaiTheTrang;
                }

                await _context.SaveChangesAsync(cancellationToken);
                return ToDto(existing, who);
            }

            var entity = new ChiSoSucKhoe
            {
                Id        = Guid.NewGuid(),
                HocSinhId = request.HocSinhId,
                NgayDo    = ngayDo,
                CanNang   = request.CanNang,
                ChieuCao  = request.ChieuCao,
                VongDau   = request.VongDau,
                VongNguc  = request.VongNguc,
                GhiChu    = request.GhiChu,
                CreatedAt = DateTime.UtcNow,

                ThangTuoi         = who?.ThangTuoi,
                Haz               = who?.Haz,
                Waz               = who?.Waz,
                Whz               = who?.Whz,
                KetLuanHaz        = who?.KetLuanHaz,
                KetLuanWaz        = who?.KetLuanWaz,
                KetLuanWhz        = who?.KetLuanWhz,
                KetLuanTongThe    = who?.KetLuanTongThe,
                TrangThaiTheTrang = who?.TrangThaiTheTrang
            };

            _context.ChiSoSucKhoes.Add(entity);
            await _context.SaveChangesAsync(cancellationToken);
            return ToDto(entity, who);
        }

        public static ChiSoSucKhoeDto ToDto(ChiSoSucKhoe e, WhoEvaluationResult? eval = null)
        {
            var thangTuoi = eval?.ThangTuoi ?? e.ThangTuoi;
            var haz = eval?.Haz ?? e.Haz;
            var waz = eval?.Waz ?? e.Waz;
            var whz = eval?.Whz ?? e.Whz;
            var klHaz = eval?.KetLuanHaz ?? e.KetLuanHaz;
            var klWaz = eval?.KetLuanWaz ?? e.KetLuanWaz;
            var klWhz = eval?.KetLuanWhz ?? e.KetLuanWhz;
            var klTong = eval?.KetLuanTongThe ?? e.KetLuanTongThe;
            var trangThai = eval?.TrangThaiTheTrang ?? e.TrangThaiTheTrang;
            var canCanThiep = eval?.CanCanThiep ?? false;
            var loiKhuyen = eval?.LoiKhuyen;

            if (eval == null && (haz == null || waz == null || whz == null) && e.CanNang.HasValue && e.CanNang > 0 && e.ChieuCao.HasValue && e.ChieuCao > 0)
            {
                var dyn = WhoGrowthStandardsService.Evaluate(e.CanNang.Value, e.ChieuCao.Value, e.NgayDo);
                thangTuoi ??= dyn.ThangTuoi;
                haz ??= dyn.Haz;
                waz ??= dyn.Waz;
                whz ??= dyn.Whz;
                klHaz ??= dyn.KetLuanHaz;
                klWaz ??= dyn.KetLuanWaz;
                klWhz ??= dyn.KetLuanWhz;
                klTong ??= dyn.KetLuanTongThe;
                trangThai ??= dyn.TrangThaiTheTrang;
                canCanThiep = dyn.CanCanThiep;
                loiKhuyen ??= dyn.LoiKhuyen;
            }

            return new ChiSoSucKhoeDto
            {
                Id = e.Id,
                HocSinhId = e.HocSinhId,
                NgayDo = e.NgayDo,
                CanNang = e.CanNang,
                ChieuCao = e.ChieuCao,
                VongDau = e.VongDau,
                VongNguc = e.VongNguc,
                GhiChu = e.GhiChu,
                ThangTuoi = thangTuoi,
                Haz = haz,
                Waz = waz,
                Whz = whz,
                KetLuanHaz = klHaz,
                KetLuanWaz = klWaz,
                KetLuanWhz = klWhz,
                KetLuanTongThe = klTong,
                TrangThaiTheTrang = trangThai,
                CanCanThiep = canCanThiep,
                LoiKhuyen = loiKhuyen
            };
        }
    }
}
