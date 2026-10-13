using ClassService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClassService.Application.Commands
{
    public class RemoveHocSinhFromLopCommand : IRequest<bool>
    {
        public Guid LopId { get; set; }
        public Guid HocSinhId { get; set; }
    }

    public class RemoveHocSinhFromLopCommandHandler : IRequestHandler<RemoveHocSinhFromLopCommand, bool>
    {
        private readonly IClassDbContext _context;
        public RemoveHocSinhFromLopCommandHandler(IClassDbContext context) => _context = context;

        public async Task<bool> Handle(RemoveHocSinhFromLopCommand request, CancellationToken cancellationToken)
        {
            var record = await _context.HocSinhLops
                .FirstOrDefaultAsync(h => h.LopId == request.LopId && h.HocSinhId == request.HocSinhId, cancellationToken);
            if (record == null) return false;

            _context.HocSinhLops.Remove(record);
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
