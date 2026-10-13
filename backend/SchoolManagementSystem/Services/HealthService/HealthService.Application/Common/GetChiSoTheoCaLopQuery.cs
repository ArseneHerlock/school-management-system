using HealthService.Application.DTOs;
using HealthService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Queries
{
    /// <summary>Lấy chỉ số sức khỏe của nhiều học sinh trong cùng ngày (view cả lớp)</summary>
    public class GetChiSoTheoCaLopQuery : IRequest<List<ChiSoSucKhoeDto>>
    {
        public List<Guid> HocSinhIds { get; set; } = new();
        public DateTime NgayDo { get; set; } = DateTime.UtcNow;
    }

    public class GetChiSoTheoCaLopQueryHandler : IRequestHandler<GetChiSoTheoCaLopQuery, List<ChiSoSucKhoeDto>>
    {
        private readonly IHealthDbContext _ctx;
        public GetChiSoTheoCaLopQueryHandler(IHealthDbContext ctx) => _ctx = ctx;

        public async Task<List<ChiSoSucKhoeDto>> Handle(GetChiSoTheoCaLopQuery request, CancellationToken cancellationToken)
        {
            var ngay = DateTime.SpecifyKind(request.NgayDo.Date, DateTimeKind.Utc);
            return await _ctx.ChiSoSucKhoes
                .AsNoTracking()
                .Where(c => request.HocSinhIds.Contains(c.HocSinhId) && c.NgayDo == ngay)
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
