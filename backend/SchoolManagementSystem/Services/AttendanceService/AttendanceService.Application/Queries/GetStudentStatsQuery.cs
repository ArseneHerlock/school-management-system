using System;
using System.Threading;
using System.Threading.Tasks;
using AttendanceService.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace AttendanceService.Application.Queries
{
    public class GetStudentStatsQuery : IRequest<string>
    {
        public Guid HocSinhId { get; set; }
        public int Thang { get; set; }
        public int Nam { get; set; }
    }

    public class GetStudentStatsQueryHandler : IRequestHandler<GetStudentStatsQuery, string>
    {
        private readonly AttendanceService.Application.Interfaces.IAttendanceDbContext _context;
        public GetStudentStatsQueryHandler(AttendanceService.Application.Interfaces.IAttendanceDbContext context) { _context = context; }

        public async Task<string> Handle(GetStudentStatsQuery request, CancellationToken cancellationToken)
        {
            var records = await _context.DiemDanhs
                .Where(d => d.HocSinhId == request.HocSinhId && d.Ngay.Month == request.Thang && d.Ngay.Year == request.Nam)
                .ToListAsync(cancellationToken);

            var tongNgayHoc = records.Count;
            var diHoc = records.Count(d => d.TrangThai == "Có mặt");
            var vangMat = records.Count(d => d.TrangThai != "Có mặt");

            return $"Thống kê tháng {request.Thang}/{request.Nam}: Đi học {diHoc} ngày, Vắng mặt {vangMat} ngày.";
        }
    }
}


