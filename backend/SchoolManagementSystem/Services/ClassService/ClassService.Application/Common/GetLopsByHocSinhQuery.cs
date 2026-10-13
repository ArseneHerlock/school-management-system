using ClassService.Application.DTOs;
using ClassService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClassService.Application.Queries
{
    public class GetLopsByHocSinhQuery : IRequest<List<LopDto>>
    {
        public Guid HocSinhId { get; set; }
    }

    public class GetLopsByHocSinhQueryHandler : IRequestHandler<GetLopsByHocSinhQuery, List<LopDto>>
    {
        private readonly IClassDbContext _context;
        public GetLopsByHocSinhQueryHandler(IClassDbContext context) => _context = context;

        public async Task<List<LopDto>> Handle(GetLopsByHocSinhQuery request, CancellationToken cancellationToken)
        {
            return await _context.HocSinhLops
                .AsNoTracking()
                .Where(h => h.HocSinhId == request.HocSinhId)
                .Join(_context.Lops.AsNoTracking(),
                    h => h.LopId,
                    l => l.Id,
                    (h, l) => new LopDto
                    {
                        Id = l.Id,
                        TenLop = l.TenLop,
                        SiSo = l.SiSo,
                        NamHoc = l.NamHoc,
                        GiaoVienChuNhiemId = l.GiaoVienChuNhiemId,
                        KhoiId = l.KhoiId
                    })
                .ToListAsync(cancellationToken);
        }
    }
}
