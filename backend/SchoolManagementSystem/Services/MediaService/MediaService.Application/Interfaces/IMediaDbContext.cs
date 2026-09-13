using MediaService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace MediaService.Application.Interfaces;

public interface IMediaDbContext
{
    DbSet<Media> Medias { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
