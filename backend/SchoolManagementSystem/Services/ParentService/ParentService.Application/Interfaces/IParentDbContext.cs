using Microsoft.EntityFrameworkCore;
using ParentService.Domain.Entities;

namespace ParentService.Application.Interfaces;

public interface IParentDbContext
{
    DbSet<PhuHuynh> PhuHuynhs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
