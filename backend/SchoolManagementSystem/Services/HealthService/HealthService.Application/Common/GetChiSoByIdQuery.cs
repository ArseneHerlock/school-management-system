using HealthService.Application.DTOs;
using HealthService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Queries
{
    /// <summary>Lấy 1 bản ghi chỉ số sức khỏe theo Id</summary>
    public class GetChiSoByIdQuery : IRequest<ChiSoSucKhoeDto?>
    {
        public Guid Id { get; set; }
    }

    public class GetChiSoByIdQueryHandler : IRequestHandler<GetChiSoByIdQuery, ChiSoSucKhoeDto?>
    {
        private readonly IHealthDbContext _ctx;
        public GetChiSoByIdQueryHandler(IHealthDbContext ctx) => _ctx = ctx;

        public async Task<ChiSoSucKhoeDto?> Handle(GetChiSoByIdQuery request, CancellationToken cancellationToken)
        {
            return await _ctx.ChiSoSucKhoes
                .AsNoTracking()
                .Where(c => c.Id == request.Id)
                .Select(c => new ChiSoSucKhoeDto
                {
                    Id       = c.Id,
                    HocSinhId = c.HocSinhId,
                    NgayDo   = c.NgayDo,
                    CanNang  = c.CanNang,
                    ChieuCao = c.ChieuCao,
                    VongDau  = c.VongDau,
                    VongNguc = c.VongNguc,
                    GhiChu   = c.GhiChu
                })
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
