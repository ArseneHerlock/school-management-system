using ClassService.Application.Interfaces;
using MediatR;
using SchoolManagementSystem.BuildingBlocks.Caching;

namespace ClassService.Application.Commands
{
    public class UpdateLopCommand : IRequest<bool>
    {
        public Guid Id { get; set; }
        public string TenLop { get; set; } = string.Empty;
        public int SiSo { get; set; }
        public string NamHoc { get; set; } = string.Empty;
        public Guid GiaoVienChuNhiemId { get; set; }
        public Guid? GiaoVienPhuId { get; set; }
        public Guid KhoiId { get; set; }
    }

    public class UpdateLopCommandHandler : IRequestHandler<UpdateLopCommand, bool>
    {
        private readonly IClassDbContext _context;
        private readonly IRedisCacheService _cache;

        public UpdateLopCommandHandler(IClassDbContext context, IRedisCacheService cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<bool> Handle(UpdateLopCommand request, CancellationToken cancellationToken)
        {
            var lop = await _context.Lops.FindAsync(new object[] { request.Id }, cancellationToken);
            if (lop == null) return false;
            lop.TenLop = request.TenLop;
            lop.SiSo = request.SiSo;
            lop.NamHoc = request.NamHoc;
            lop.GiaoVienChuNhiemId = request.GiaoVienChuNhiemId;
            lop.GiaoVienPhuId = request.GiaoVienPhuId;
            lop.KhoiId = request.KhoiId;
            await _context.SaveChangesAsync(cancellationToken);

            await _cache.RemoveAsync("sms:class:list", cancellationToken);
            await _cache.RemoveAsync($"sms:class:detail:{request.Id}", cancellationToken);

            return true;
        }
    }
}
