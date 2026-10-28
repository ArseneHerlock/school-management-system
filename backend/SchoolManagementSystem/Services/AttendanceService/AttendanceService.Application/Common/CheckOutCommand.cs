using System;
using System.Threading;
using System.Threading.Tasks;
using AttendanceService.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using AttendanceService.Application.Common;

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
            var nowVietnam = VietnamTime.Now;
            var today = DateTime.SpecifyKind(request.Ngay?.Date ?? nowVietnam.Date, DateTimeKind.Utc);
            var nowVnTime = nowVietnam.TimeOfDay;

            var diemDanh = await _context.DiemDanhs
                .Where(d => d.HocSinhId == request.HocSinhId && d.Ngay == today)
                .OrderByDescending(d => d.GioDen)
                .FirstOrDefaultAsync(cancellationToken);

            if (diemDanh == null)
            {
                diemDanh = new DiemDanh
                {
                    Id = Guid.NewGuid(),
                    HocSinhId = request.HocSinhId,
                    Ngay = today,
                    TrangThai = "Có mặt",
                    GioDen = nowVnTime,
                    GioVe = nowVnTime
                };
                _context.DiemDanhs.Add(diemDanh);
            }
            else
            {
                diemDanh.GioVe = nowVnTime;
            }

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
