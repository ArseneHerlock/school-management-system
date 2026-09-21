using ClassService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassService.Application.Interfaces
{
    public interface IClassDbContext
    {
        DbSet<Lop> Lops { get; set; }
        DbSet<HocSinhLop> HocSinhLops { get; set; }
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
