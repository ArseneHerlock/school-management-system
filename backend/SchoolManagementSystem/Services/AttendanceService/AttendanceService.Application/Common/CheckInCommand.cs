using System;
using System.Threading;
using System.Threading.Tasks;
using AttendanceService.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using AttendanceService.Application.Interfaces;
using AttendanceService.Application.Common;

namespace AttendanceService.Application.Commands
{
    public class CheckInCommand : IRequest<CheckInResult>
    {
        public Guid HocSinhId { get; set; }
        public string TrangThai { get; set; } = "Có mặt";
        public DateTime? Ngay { get; set; }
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
            var nowVietnam = VietnamTime.Now;
            var ngay = DateTime.SpecifyKind(request.Ngay?.Date ?? nowVietnam.Date, DateTimeKind.Utc);
            var diemDanh = await _context.DiemDanhs
                .FirstOrDefaultAsync(x => x.HocSinhId == request.HocSinhId && x.Ngay == ngay, cancellationToken);

            var nowVnTime = nowVietnam.TimeOfDay;

            if (diemDanh is null)
            {
                diemDanh = new DiemDanh
                {
                    Id = Guid.NewGuid(),
                    HocSinhId = request.HocSinhId,
                    Ngay = ngay,
                    TrangThai = request.TrangThai,
                    GioDen = nowVnTime
                };
                _context.DiemDanhs.Add(diemDanh);
            }
            else
            {
                // Một học sinh chỉ có một kết quả điểm danh trong một ngày.
                // Xác nhận lại sẽ cập nhật kết quả và giờ thực tế bấm nút.
                diemDanh.TrangThai = request.TrangThai;
                diemDanh.GioDen = nowVnTime;
            }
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
