using NewsService.Application.DTOs;
using NewsService.Domain.Enums;

namespace NewsService.Application.Interfaces;

public interface INewsRealtimeNotifier
{
    Task NotifyCreatedAsync(TinTucDto news, CancellationToken cancellationToken = default);
    Task NotifyUpdatedAsync(TinTucDto news, CancellationToken cancellationToken = default);
    Task NotifyDeletedAsync(Guid newsId, PhamViApDung phamVi, CancellationToken cancellationToken = default);
}
