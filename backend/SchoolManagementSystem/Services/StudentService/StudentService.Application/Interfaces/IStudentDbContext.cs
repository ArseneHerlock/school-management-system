using Microsoft.EntityFrameworkCore;
using StudentService.Domain.Entities;

namespace StudentService.Application.Interfaces;

public interface IStudentDbContext
{
    DbSet<HocSinh> HocSinhs { get; }
    DbSet<HocSinh_PhuHuynh> HocSinh_PhuHuynhs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
