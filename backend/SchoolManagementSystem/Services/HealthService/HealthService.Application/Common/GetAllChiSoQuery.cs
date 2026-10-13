using HealthService.Application.DTOs;
using HealthService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Queries
{
    /// <summary>Lấy danh sách các chỉ số sức khỏe với bộ lọc tùy chọn</summary>
    public class GetAllChiSoQuery : IRequest<List<ChiSoSucKhoeDto>>
    {
        public Guid? HocSinhId { get; set; }
        public DateTime? NgayDo { get; set; }
        public int? NamHoc { get; set; }
    }

    public class GetAllChiSoQueryHandler : IRequestHandler<GetAllChiSoQuery, List<ChiSoSucKhoeDto>>
    {
        private readonly IHealthDbContext _ctx;
        public GetAllChiSoQueryHandler(IHealthDbContext ctx) => _ctx = ctx;

        public async Task<List<ChiSoSucKhoeDto>> Handle(GetAllChiSoQuery request, CancellationToken cancellationToken)
        {
            var query = _ctx.ChiSoSucKhoes.AsNoTracking().AsQueryable();

            if (request.HocSinhId.HasValue)
            {
                query = query.Where(c => c.HocSinhId == request.HocSinhId.Value);
            }

            if (request.NgayDo.HasValue)
            {
                var utcDate = DateTime.SpecifyKind(request.NgayDo.Value.Date, DateTimeKind.Utc);
                query = query.Where(c => c.NgayDo == utcDate);
            }

            if (request.NamHoc.HasValue)
            {
                query = query.Where(c => c.NgayDo.Year == request.NamHoc.Value);
            }

            return await query
                .OrderByDescending(c => c.NgayDo)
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
                })
                .ToListAsync(cancellationToken);
        }
    }
}
