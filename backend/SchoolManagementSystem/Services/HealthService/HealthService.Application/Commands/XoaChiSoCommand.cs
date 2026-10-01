using HealthService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Commands
{
    /// <summary>Xóa 1 bản ghi chỉ số sức khỏe theo Id. Yêu cầu quyền ADMIN.</summary>
    public class XoaChiSoCommand : IRequest<bool>
    {
        public Guid Id { get; set; }
    }

    public class XoaChiSoCommandHandler : IRequestHandler<XoaChiSoCommand, bool>
    {
        private readonly IHealthDbContext _ctx;
        public XoaChiSoCommandHandler(IHealthDbContext ctx) => _ctx = ctx;

        public async Task<bool> Handle(XoaChiSoCommand request, CancellationToken cancellationToken)
        {
            var entity = await _ctx.ChiSoSucKhoes
                .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

            if (entity == null) return false;

            _ctx.ChiSoSucKhoes.Remove(entity);
            await _ctx.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
