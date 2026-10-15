using ClassService.Application.DTOs;
using ClassService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.BuildingBlocks.Caching;

namespace ClassService.Application.Queries
{
    public class GetLopByIdQuery : IRequest<LopDto?>
    {
        public Guid Id { get; set; }
    }

    public class GetLopByIdQueryHandler : IRequestHandler<GetLopByIdQuery, LopDto?>
    {
        private readonly IClassDbContext _context;
        private readonly IRedisCacheService _cache;

        public GetLopByIdQueryHandler(IClassDbContext context, IRedisCacheService cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<LopDto?> Handle(GetLopByIdQuery request, CancellationToken cancellationToken)
        {
            return await _cache.GetOrCreateAsync(
                $"sms:class:detail:{request.Id}",
                async ct =>
                {
                    var lop = await _context.Lops.FirstOrDefaultAsync(l => l.Id == request.Id, ct);
                    if (lop == null) return null;
                    return new LopDto { Id = lop.Id, TenLop = lop.TenLop, SiSo = lop.SiSo, NamHoc = lop.NamHoc, GiaoVienChuNhiemId = lop.GiaoVienChuNhiemId, KhoiId = lop.KhoiId };
                },
                TimeSpan.FromMinutes(15),
                cancellationToken);
        }
    }
}
