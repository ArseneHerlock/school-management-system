using HealthService.Application.DTOs;
using HealthService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Commands
{
    /// <summary>
    /// Cập nhật chỉ số sức khỏe của 1 bản ghi cụ thể (theo Id).
    /// Chỉ cập nhật các trường được truyền vào (null = giữ nguyên giá trị cũ).
    /// </summary>
    public class CapNhatChiSoCommand : IRequest<ChiSoSucKhoeDto?>
    {
        public Guid Id { get; set; }
        public decimal? CanNang { get; set; }
        public decimal? ChieuCao { get; set; }
        public decimal? VongDau { get; set; }
        public decimal? VongNguc { get; set; }
        public string? GhiChu { get; set; }
    }

    public class CapNhatChiSoCommandHandler : IRequestHandler<CapNhatChiSoCommand, ChiSoSucKhoeDto?>
    {
        private readonly IHealthDbContext _ctx;
        public CapNhatChiSoCommandHandler(IHealthDbContext ctx) => _ctx = ctx;

        public async Task<ChiSoSucKhoeDto?> Handle(CapNhatChiSoCommand request, CancellationToken cancellationToken)
        {
            var entity = await _ctx.ChiSoSucKhoes
                .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

            if (entity == null) return null;

            // Partial update: chỉ ghi đè nếu client truyền giá trị
            if (request.CanNang.HasValue)  entity.CanNang  = request.CanNang;
            if (request.ChieuCao.HasValue) entity.ChieuCao = request.ChieuCao;
            if (request.VongDau.HasValue)  entity.VongDau  = request.VongDau;
            if (request.VongNguc.HasValue) entity.VongNguc = request.VongNguc;
            if (request.GhiChu != null)    entity.GhiChu   = request.GhiChu;

            await _ctx.SaveChangesAsync(cancellationToken);

            return new ChiSoSucKhoeDto
            {
                Id        = entity.Id,
                HocSinhId = entity.HocSinhId,
                NgayDo    = entity.NgayDo,
                CanNang   = entity.CanNang,
                ChieuCao  = entity.ChieuCao,
                VongDau   = entity.VongDau,
                VongNguc  = entity.VongNguc,
                GhiChu    = entity.GhiChu
            };
        }
    }
}
