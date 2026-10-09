using System;
using System.Threading;
using System.Threading.Tasks;
using AttendanceService.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace AttendanceService.Application.Commands
{
    public class CheckOutCommand : IRequest<bool>
    {
        public Guid HocSinhId { get; set; }
        public DateTime? Ngay { get; set; }
    }

    public class CheckOutCommandHandler : IRequestHandler<CheckOutCommand, bool>
    {
        private readonly AttendanceService.Application.Interfaces.IAttendanceDbContext _context;
        public CheckOutCommandHandler(AttendanceService.Application.Interfaces.IAttendanceDbContext context) { _context = context; }

        public async Task<bool> Handle(CheckOutCommand request, CancellationToken cancellationToken)
        {
            var today = request.Ngay?.Date ?? DateTime.UtcNow.Date;
            var diemDanh = await _context.DiemDanhs
                .Where(d => d.HocSinhId == request.HocSinhId && d.Ngay == today)
                .OrderByDescending(d => d.GioDen)
                .FirstOrDefaultAsync(cancellationToken);

            if (diemDanh == null) return false;

            diemDanh.GioVe = DateTime.UtcNow.TimeOfDay;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}


