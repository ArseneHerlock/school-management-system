using System;
using System.Threading;
using System.Threading.Tasks;
using AttendanceService.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AttendanceService.Application.Commands
{
    public class CheckInCommand : IRequest<Guid>
    {
        public Guid HocSinhId { get; set; }
        public string TrangThai { get; set; } = "Có mặt";
    }

    public class CheckInCommandHandler : IRequestHandler<CheckInCommand, Guid>
    {
        private readonly AttendanceService.Application.Interfaces.IAttendanceDbContext _context;
        public CheckInCommandHandler(AttendanceService.Application.Interfaces.IAttendanceDbContext context) { _context = context; }

        public async Task<Guid> Handle(CheckInCommand request, CancellationToken cancellationToken)
        {
            var diemDanh = new DiemDanh
            {
                Id = Guid.NewGuid(),
                HocSinhId = request.HocSinhId,
                Ngay = DateTime.UtcNow.Date,
                TrangThai = request.TrangThai,
                GioDen = DateTime.UtcNow.TimeOfDay
            };
            
            _context.DiemDanhs.Add(diemDanh);
            await _context.SaveChangesAsync(cancellationToken);
            return diemDanh.Id;
        }
    }
}


