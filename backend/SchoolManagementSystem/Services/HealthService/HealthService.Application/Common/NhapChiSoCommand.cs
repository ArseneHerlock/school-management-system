using HealthService.Application.DTOs;
using HealthService.Application.Interfaces;
using HealthService.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Commands
{
    /// <summary>
    /// Nhập hoặc cập nhật chỉ số sức khỏe cho một học sinh trong ngày đo.
    /// Nếu đã có bản ghi cho (HocSinhId, NgayDo) thì cập nhật, chưa có thì tạo mới.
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
    }

    public class NhapChiSoCommandHandler : IRequestHandler<NhapChiSoCommand, ChiSoSucKhoeDto>
    {
        private readonly IHealthDbContext _context;
        public NhapChiSoCommandHandler(IHealthDbContext context) => _context = context;

        public async Task<ChiSoSucKhoeDto> Handle(NhapChiSoCommand request, CancellationToken cancellationToken)
        {
            // Ensure UTC date for Npgsql timestamp with time zone compatibility
            var ngayDo = DateTime.SpecifyKind(request.NgayDo.Date, DateTimeKind.Utc);

            // Upsert: tìm bản ghi cùng học sinh và ngày đo
            var existing = await _context.ChiSoSucKhoes
                .FirstOrDefaultAsync(c => c.HocSinhId == request.HocSinhId && c.NgayDo == ngayDo, cancellationToken);

            if (existing != null)
            {
                // Cập nhật nếu có giá trị mới
                if (request.CanNang.HasValue)  existing.CanNang  = request.CanNang;
                if (request.ChieuCao.HasValue) existing.ChieuCao = request.ChieuCao;
                if (request.VongDau.HasValue)  existing.VongDau  = request.VongDau;
                if (request.VongNguc.HasValue) existing.VongNguc = request.VongNguc;
                if (request.GhiChu != null)    existing.GhiChu   = request.GhiChu;
                await _context.SaveChangesAsync(cancellationToken);
                return ToDto(existing);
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
                CreatedAt = DateTime.UtcNow
            };
            _context.ChiSoSucKhoes.Add(entity);
            await _context.SaveChangesAsync(cancellationToken);
            return ToDto(entity);
        }

        private static ChiSoSucKhoeDto ToDto(ChiSoSucKhoe e) => new()
        {
            Id = e.Id,
            HocSinhId = e.HocSinhId,
            NgayDo = e.NgayDo,
            CanNang = e.CanNang,
            ChieuCao = e.ChieuCao,
            VongDau = e.VongDau,
            VongNguc = e.VongNguc,
            GhiChu = e.GhiChu
        };
    }
}
