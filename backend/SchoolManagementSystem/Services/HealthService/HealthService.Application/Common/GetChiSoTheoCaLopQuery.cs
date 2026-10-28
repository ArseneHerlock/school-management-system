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
    /// <summary>Lấy chỉ số sức khỏe của nhiều học sinh trong cùng ngày (view cả lớp) kèm chuẩn WHO</summary>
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
            var entities = await _ctx.ChiSoSucKhoes
                .AsNoTracking()
                .Where(c => request.HocSinhIds.Contains(c.HocSinhId) && c.NgayDo == ngay)
                .ToListAsync(cancellationToken);

            return entities.Select(c => NhapChiSoCommandHandler.ToDto(c)).ToList();
        }
    }
}
