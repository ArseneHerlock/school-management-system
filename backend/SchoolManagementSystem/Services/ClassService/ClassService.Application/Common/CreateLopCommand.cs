using ClassService.Application.DTOs;
using ClassService.Application.Interfaces;
using ClassService.Domain.Entities;
using MediatR;
using SchoolManagementSystem.BuildingBlocks.Caching;

namespace ClassService.Application.Commands
{
    public class CreateLopCommand : IRequest<LopDto>
    {
        public string TenLop { get; set; } = string.Empty;
        public int SiSo { get; set; }
        public string NamHoc { get; set; } = string.Empty;
        public Guid GiaoVienChuNhiemId { get; set; }
        public Guid? GiaoVienPhuId { get; set; }
        public Guid KhoiId { get; set; }
    }

    public class CreateLopCommandHandler : IRequestHandler<CreateLopCommand, LopDto>
    {
        private readonly IClassDbContext _context;
        private readonly IRedisCacheService _cache;

        public CreateLopCommandHandler(IClassDbContext context, IRedisCacheService cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<LopDto> Handle(CreateLopCommand request, CancellationToken cancellationToken)
        {
            var lop = new Lop
            {
                Id = Guid.NewGuid(),
                TenLop = request.TenLop,
                SiSo = request.SiSo,
                NamHoc = request.NamHoc,
                GiaoVienChuNhiemId = request.GiaoVienChuNhiemId,
                GiaoVienPhuId = request.GiaoVienPhuId,
                KhoiId = request.KhoiId
            };
            _context.Lops.Add(lop);
            await _context.SaveChangesAsync(cancellationToken);

            await _cache.RemoveAsync("sms:class:list", cancellationToken);

            return new LopDto
            {
                Id = lop.Id,
                TenLop = lop.TenLop,
                SiSo = lop.SiSo,
                NamHoc = lop.NamHoc,
                GiaoVienChuNhiemId = lop.GiaoVienChuNhiemId,
                GiaoVienPhuId = lop.GiaoVienPhuId,
                KhoiId = lop.KhoiId
            };
        }
    }
}
