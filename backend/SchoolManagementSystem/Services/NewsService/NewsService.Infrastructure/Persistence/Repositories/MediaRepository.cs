using Microsoft.EntityFrameworkCore;
using NewsService.Domain.Entities;
using NewsService.Domain.Interfaces.Repositories;

namespace NewsService.Infrastructure.Persistence.Repositories;

public class MediaRepository : IMediaRepository
{
    private readonly NewsDbContext _context;

    public MediaRepository(NewsDbContext context)
    {
        _context = context;
    }

    public async Task<Media?> LayTheoIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Medias.FindAsync(new object[] { id }, ct);
    }

    public async Task<IReadOnlyList<Media>> LayTheoTinTucAsync(Guid tinTucId, CancellationToken ct = default)
    {
        return await _context.Medias
            .Where(m => m.TinTucId == tinTucId)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task ThemAsync(Media media, CancellationToken ct = default)
    {
        await _context.Medias.AddAsync(media, ct);
    }

    public Task XoaAsync(Media media, CancellationToken ct = default)
    {
        _context.Medias.Remove(media);
        return Task.CompletedTask;
    }
}
