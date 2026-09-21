using ClassService.Application.DTOs;
using ClassService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClassService.Application.Queries
{
    public class GetLopByIdQuery : IRequest<LopDto?>
    {
        public Guid Id { get; set; }
    }

    public class GetLopByIdQueryHandler : IRequestHandler<GetLopByIdQuery, LopDto?>
    {
        private readonly IClassDbContext _context;
        public GetLopByIdQueryHandler(IClassDbContext context) => _context = context;

        public async Task<LopDto?> Handle(GetLopByIdQuery request, CancellationToken cancellationToken)
        {
            var lop = await _context.Lops.FirstOrDefaultAsync(l => l.Id == request.Id, cancellationToken);
            if (lop == null) return null;
            return new LopDto { Id = lop.Id, TenLop = lop.TenLop, SiSo = lop.SiSo, NamHoc = lop.NamHoc, GiaoVienChuNhiemId = lop.GiaoVienChuNhiemId, KhoiId = lop.KhoiId };
        }
    }
}
