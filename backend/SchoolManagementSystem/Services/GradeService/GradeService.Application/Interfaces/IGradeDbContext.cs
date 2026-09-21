using GradeService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GradeService.Application.Interfaces;

public interface IGradeDbContext
{
    DbSet<Khoi> Khois { get; set; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}