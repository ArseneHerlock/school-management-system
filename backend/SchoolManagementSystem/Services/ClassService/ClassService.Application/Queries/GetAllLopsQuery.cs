using ClassService.Application.DTOs;
using ClassService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClassService.Application.Queries
{
    public class GetAllLopsQuery : IRequest<List<LopDto>> { }

    public class GetAllLopsQueryHandler : IRequestHandler<GetAllLopsQuery, List<LopDto>>
    {
        private readonly IClassDbContext _context;
        public GetAllLopsQueryHandler(IClassDbContext context) => _context = context;

        public async Task<List<LopDto>> Handle(GetAllLopsQuery request, CancellationToken cancellationToken)
        {
            return await _context.Lops.Select(l => new LopDto
            {
                Id = l.Id,
                TenLop = l.TenLop,
                SiSo = l.SiSo,
                NamHoc = l.NamHoc,
                GiaoVienChuNhiemId = l.GiaoVienChuNhiemId,
                KhoiId = l.KhoiId
            }).ToListAsync(cancellationToken);
        }
    }
}
