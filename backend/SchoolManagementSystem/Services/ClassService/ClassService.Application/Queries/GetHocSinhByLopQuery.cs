using ClassService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClassService.Application.Queries
{
    public class HocSinhInLopDto
    {
        public Guid HocSinhId { get; set; }
        public DateTime NgayVaoLop { get; set; }
    }

    public class GetHocSinhByLopQuery : IRequest<List<HocSinhInLopDto>>
    {
        public Guid LopId { get; set; }
    }

    public class GetHocSinhByLopQueryHandler : IRequestHandler<GetHocSinhByLopQuery, List<HocSinhInLopDto>>
    {
        private readonly IClassDbContext _context;
        public GetHocSinhByLopQueryHandler(IClassDbContext context) => _context = context;

        public async Task<List<HocSinhInLopDto>> Handle(GetHocSinhByLopQuery request, CancellationToken cancellationToken)
        {
            return await _context.HocSinhLops
                .Where(h => h.LopId == request.LopId)
                .Select(h => new HocSinhInLopDto { HocSinhId = h.HocSinhId, NgayVaoLop = h.NgayVaoLop })
                .ToListAsync(cancellationToken);
        }
    }
}
