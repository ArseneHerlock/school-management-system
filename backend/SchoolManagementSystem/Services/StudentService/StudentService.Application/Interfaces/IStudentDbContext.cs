using Microsoft.EntityFrameworkCore;
using StudentService.Domain.Entities;

namespace StudentService.Application.Interfaces;

public interface IStudentDbContext
{
    DbSet<HocSinh> HocSinhs { get; }
    DbSet<PhuHuynh> PhuHuynhs { get; }
    DbSet<PhuHuynh_HocSinh> PhuHuynh_HocSinhs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
