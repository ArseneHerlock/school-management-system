using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using NewsService.API.Hubs;
using NewsService.Application.DTOs;
using NewsService.Application.Interfaces;
using NewsService.Domain.Enums;

namespace NewsService.API.Realtime;

public sealed class SignalRNewsRealtimeNotifier : INewsRealtimeNotifier
{
    private static readonly string[] AllRecipientGroups =
        ["ADMIN", "NHAN_SU", "PHU_HUYNH", "GIAO_VIEN", "HOC_SINH"];

    private readonly IHubContext<NewsHub> _hub;
    private readonly ILogger<SignalRNewsRealtimeNotifier> _logger;

    public SignalRNewsRealtimeNotifier(
        IHubContext<NewsHub> hub,
        ILogger<SignalRNewsRealtimeNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public Task NotifyCreatedAsync(TinTucDto news, CancellationToken cancellationToken = default) =>
        SendToScopeAsync("ReceiveNews", news.PhamVi, news, cancellationToken);

    public Task NotifyUpdatedAsync(TinTucDto news, CancellationToken cancellationToken = default) =>
        SendToScopeAsync("ReceiveNews", news.PhamVi, news, cancellationToken);

    public Task NotifyDeletedAsync(
        Guid newsId,
        PhamViApDung phamVi,
        CancellationToken cancellationToken = default) =>
        SendToScopeAsync("NewsDeleted", phamVi, new { id = newsId }, cancellationToken);

    private async Task SendToScopeAsync(
        string method,
        PhamViApDung phamVi,
        object payload,
        CancellationToken cancellationToken)
    {
        try
        {
            var groups = GroupsFor(phamVi);
            if (groups.Count == 0)
                return;

            await Task.WhenAll(groups.Select(group =>
                _hub.Clients.Group(group).SendAsync(method, payload, cancellationToken)));

            _logger.LogInformation(
                "SignalR news event sent. Method={Method}, Scope={Scope}, Groups={Groups}",
                method, phamVi, string.Join(',', groups));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "SignalR news event could not be delivered. Method={Method}, Scope={Scope}",
                method, phamVi);
        }
    }

    private static IReadOnlyList<string> GroupsFor(PhamViApDung phamVi) => phamVi switch
    {
        PhamViApDung.TatCa => AllRecipientGroups,
        PhamViApDung.GiaoVien => ["GIAO_VIEN", "ADMIN", "NHAN_SU"],
        PhamViApDung.PhuHuynh => ["PHU_HUYNH", "ADMIN", "NHAN_SU"],
        PhamViApDung.HocSinh => ["HOC_SINH", "ADMIN", "NHAN_SU"],
        _ => []
    };
}
