using ClassService.Application.DTOs;
using ClassService.Application.Interfaces;
using ClassService.Domain.Entities;
using MediatR;

namespace ClassService.Application.Commands
{
    public class CreateLopCommand : IRequest<LopDto>
    {
        public string TenLop { get; set; } = string.Empty;
        public int SiSo { get; set; }
        public string NamHoc { get; set; } = string.Empty;
        public Guid GiaoVienChuNhiemId { get; set; }
        public Guid KhoiId { get; set; }
    }

    public class CreateLopCommandHandler : IRequestHandler<CreateLopCommand, LopDto>
    {
        private readonly IClassDbContext _context;
        public CreateLopCommandHandler(IClassDbContext context) => _context = context;

        public async Task<LopDto> Handle(CreateLopCommand request, CancellationToken cancellationToken)
        {
            var lop = new Lop
            {
                Id = Guid.NewGuid(),
                TenLop = request.TenLop,
                SiSo = request.SiSo,
                NamHoc = request.NamHoc,
                GiaoVienChuNhiemId = request.GiaoVienChuNhiemId,
                KhoiId = request.KhoiId
            };
            _context.Lops.Add(lop);
            await _context.SaveChangesAsync(cancellationToken);
            return new LopDto { Id = lop.Id, TenLop = lop.TenLop, SiSo = lop.SiSo, NamHoc = lop.NamHoc, GiaoVienChuNhiemId = lop.GiaoVienChuNhiemId, KhoiId = lop.KhoiId };
        }
    }
}
