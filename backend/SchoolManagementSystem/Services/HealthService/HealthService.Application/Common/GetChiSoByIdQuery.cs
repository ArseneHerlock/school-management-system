using System.Threading;
using System.Threading.Tasks;
using HealthService.Application.Commands;
using HealthService.Application.DTOs;
using HealthService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Queries
{
    /// <summary>Lấy 1 bản ghi chỉ số sức khỏe theo Id kèm chuẩn WHO</summary>
    public class GetChiSoByIdQuery : IRequest<ChiSoSucKhoeDto?>
    {
        public Guid Id { get; set; }
    }

    public class GetChiSoByIdQueryHandler : IRequestHandler<GetChiSoByIdQuery, ChiSoSucKhoeDto?>
    {
        private readonly IHealthDbContext _ctx;
        public GetChiSoByIdQueryHandler(IHealthDbContext ctx) => _ctx = ctx;

        public async Task<ChiSoSucKhoeDto?> Handle(GetChiSoByIdQuery request, CancellationToken cancellationToken)
        {
            var entity = await _ctx.ChiSoSucKhoes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

            return entity != null ? NhapChiSoCommandHandler.ToDto(entity) : null;
        }
    }
}
