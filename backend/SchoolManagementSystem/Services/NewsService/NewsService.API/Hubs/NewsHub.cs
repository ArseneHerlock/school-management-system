using Microsoft.AspNetCore.SignalR;

namespace NewsService.API.Hubs
{
    /// <summary>
    /// SignalR Hub để đẩy tin tức mới realtime cho frontend.
    /// Khi admin đăng bài mới, tất cả client đang kết nối đều nhận được ngay lập tức.
    /// </summary>
    public class NewsHub : Hub
    {
        // Client join vào nhóm theo role để nhận tin tức phù hợp
        public async Task JoinRoleGroup(string role)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, role);
        }

        public async Task LeaveRoleGroup(string role)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, role);
        }
    }
}
