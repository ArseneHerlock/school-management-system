using HealthService.Application.DTOs;
using HealthService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Queries
{
    /// <summary>Lấy toàn bộ lịch sử chỉ số của một học sinh (sort ngày giảm dần)</summary>
    public class GetChiSoByHocSinhQuery : IRequest<List<ChiSoSucKhoeDto>>
    {
        public Guid HocSinhId { get; set; }
        public int? NamHoc { get; set; } // null = tất cả
    }

    public class GetChiSoByHocSinhQueryHandler : IRequestHandler<GetChiSoByHocSinhQuery, List<ChiSoSucKhoeDto>>
    {
        private readonly IHealthDbContext _ctx;
        public GetChiSoByHocSinhQueryHandler(IHealthDbContext ctx) => _ctx = ctx;

        public async Task<List<ChiSoSucKhoeDto>> Handle(GetChiSoByHocSinhQuery request, CancellationToken cancellationToken)
        {
            var query = _ctx.ChiSoSucKhoes.AsNoTracking().Where(c => c.HocSinhId == request.HocSinhId);
            if (request.NamHoc.HasValue)
                query = query.Where(c => c.NgayDo.Year == request.NamHoc.Value);

            return await query.OrderByDescending(c => c.NgayDo)
                .Select(c => new ChiSoSucKhoeDto
                {
                    Id = c.Id,
                    HocSinhId = c.HocSinhId,
                    NgayDo = c.NgayDo,
                    CanNang = c.CanNang,
                    ChieuCao = c.ChieuCao,
                    VongDau = c.VongDau,
                    VongNguc = c.VongNguc,
                    GhiChu = c.GhiChu
                }).ToListAsync(cancellationToken);
        }
    }
}
