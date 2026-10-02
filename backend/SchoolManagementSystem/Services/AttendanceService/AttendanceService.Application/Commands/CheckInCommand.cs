using System;
using System.Threading;
using System.Threading.Tasks;
using AttendanceService.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using AttendanceService.Application.Interfaces;

namespace AttendanceService.Application.Commands
{
    public class CheckInCommand : IRequest<CheckInResult>
    {
        public Guid HocSinhId { get; set; }
        public string TrangThai { get; set; } = "Có mặt";
    }

    public class CheckInResult
    {
        public Guid Id { get; set; }
        public Guid HocSinhId { get; set; }
        public string TrangThai { get; set; } = string.Empty;
        public DateTime Ngay { get; set; }
        public TimeSpan? GioDen { get; set; }
    }

    public class CheckInCommandHandler : IRequestHandler<CheckInCommand, CheckInResult>
    {
        private readonly IAttendanceDbContext _context;
        public CheckInCommandHandler(IAttendanceDbContext context) => _context = context;

        public async Task<CheckInResult> Handle(CheckInCommand request, CancellationToken cancellationToken)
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

            return new CheckInResult
            {
                Id = diemDanh.Id,
                HocSinhId = diemDanh.HocSinhId,
                TrangThai = diemDanh.TrangThai,
                Ngay = diemDanh.Ngay,
                GioDen = diemDanh.GioDen
            };
        }
    }
}
