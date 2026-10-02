using AttendanceService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace AttendanceService.Application.Interfaces
{
    public interface IAttendanceDbContext
    {
        DbSet<HocSinh> HocSinhs { get; set; }
        DbSet<DiemDanh> DiemDanhs { get; set; }
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}

