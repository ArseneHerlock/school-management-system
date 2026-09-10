using NewsService.Domain.Entities;

namespace NewsService.Domain.Interfaces.Repositories;

public interface IMediaRepository
{
    Task<Media?> LayTheoIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Media>> LayTheoTinTucAsync(Guid tinTucId, CancellationToken ct = default);
    Task ThemAsync(Media media, CancellationToken ct = default);
    Task XoaAsync(Media media, CancellationToken ct = default);
}
