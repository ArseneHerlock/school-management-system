using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HealthService.Application.Commands;
using HealthService.Application.Common.WhoStandards;
using HealthService.Application.DTOs;
using HealthService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Queries
{
    /// <summary>Lấy toàn bộ lịch sử chỉ số của một học sinh (sort ngày giảm dần) kèm chuẩn WHO</summary>
    public class GetChiSoByHocSinhQuery : IRequest<List<ChiSoSucKhoeDto>>
    {
        public Guid HocSinhId { get; set; }
        public int? NamHoc { get; set; } // null = tất cả
        public DateTime? NgaySinh { get; set; }
        public string? GioiTinh { get; set; }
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

            var entities = await query.OrderByDescending(c => c.NgayDo).ToListAsync(cancellationToken);
            return entities.Select(c =>
            {
                WhoEvaluationResult? eval = null;
                if (c.CanNang.HasValue && c.CanNang > 0 && c.ChieuCao.HasValue && c.ChieuCao > 0 && (request.NgaySinh.HasValue || c.ThangTuoi.HasValue || !string.IsNullOrWhiteSpace(request.GioiTinh)))
                {
                    eval = WhoGrowthStandardsService.Evaluate(
                        c.CanNang.Value,
                        c.ChieuCao.Value,
                        c.NgayDo,
                        request.NgaySinh,
                        request.GioiTinh,
                        c.ThangTuoi
                    );
                }
                return NhapChiSoCommandHandler.ToDto(c, eval);
            }).ToList();
        }
    }
}
