using ClassService.Application.DTOs;
using ClassService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.BuildingBlocks.Caching;

namespace ClassService.Application.Queries
{
    public class GetAllLopsQuery : IRequest<List<LopDto>> { }

    public class GetAllLopsQueryHandler : IRequestHandler<GetAllLopsQuery, List<LopDto>>
    {
        private readonly IClassDbContext _context;
        private readonly IRedisCacheService _cache;

        public GetAllLopsQueryHandler(IClassDbContext context, IRedisCacheService cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<List<LopDto>> Handle(GetAllLopsQuery request, CancellationToken cancellationToken)
        {
            return await _cache.GetOrCreateAsync(
                "sms:class:list",
                async ct => await _context.Lops.Select(l => new LopDto
                {
                    Id = l.Id,
                    TenLop = l.TenLop,
                    SiSo = l.SiSo,
                    NamHoc = l.NamHoc,
                    GiaoVienChuNhiemId = l.GiaoVienChuNhiemId,
                    KhoiId = l.KhoiId
                }).ToListAsync(ct),
                TimeSpan.FromMinutes(15),
                cancellationToken);
        }
    }
}
