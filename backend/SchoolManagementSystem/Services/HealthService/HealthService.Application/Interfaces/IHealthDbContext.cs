using HealthService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HealthService.Application.Interfaces
{
    public interface IHealthDbContext
    {
        DbSet<ChiSoSucKhoe> ChiSoSucKhoes { get; set; }
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
