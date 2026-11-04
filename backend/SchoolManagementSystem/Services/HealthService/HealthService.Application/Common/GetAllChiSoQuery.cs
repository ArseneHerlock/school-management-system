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

namespace HealthService.Application.Queries
{
    /// <summary>Lấy danh sách các chỉ số sức khỏe với bộ lọc tùy chọn, kèm Z-score và kết luận WHO</summary>
    public class GetAllChiSoQuery : IRequest<List<ChiSoSucKhoeDto>>
    {
        public Guid? HocSinhId { get; set; }
        public DateTime? NgayDo { get; set; }
        public int? Thang { get; set; }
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

            if (request.Thang.HasValue && request.Thang.Value >= 1 && request.Thang.Value <= 12)
            {
                query = query.Where(c => c.NgayDo.Month == request.Thang.Value);
            }

            if (request.NamHoc.HasValue)
            {
                query = query.Where(c => c.NgayDo.Year == request.NamHoc.Value);
            }

            var entities = await query
                .OrderByDescending(c => c.NgayDo)
                .ToListAsync(cancellationToken);

            return entities.Select(c => NhapChiSoCommandHandler.ToDto(c)).ToList();
        }
    }
}
