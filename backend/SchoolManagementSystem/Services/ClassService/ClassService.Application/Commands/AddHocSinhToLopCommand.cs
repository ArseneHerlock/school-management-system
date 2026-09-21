using ClassService.Application.Interfaces;
using ClassService.Domain.Entities;
using MediatR;

namespace ClassService.Application.Commands
{
    public class AddHocSinhToLopCommand : IRequest<bool>
    {
        public Guid LopId { get; set; }
        public Guid HocSinhId { get; set; }
    }

    public class AddHocSinhToLopCommandHandler : IRequestHandler<AddHocSinhToLopCommand, bool>
    {
        private readonly IClassDbContext _context;
        public AddHocSinhToLopCommandHandler(IClassDbContext context) => _context = context;

        public async Task<bool> Handle(AddHocSinhToLopCommand request, CancellationToken cancellationToken)
        {
            var exists = _context.Lops.Any(l => l.Id == request.LopId);
            if (!exists) return false;
            _context.HocSinhLops.Add(new HocSinhLop
            {
                Id = Guid.NewGuid(),
                LopId = request.LopId,
                HocSinhId = request.HocSinhId,
                NgayVaoLop = DateTime.UtcNow
            });
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
