using Microsoft.AspNetCore.SignalR;

namespace AttendanceService.API.Hubs
{
    /// <summary>
    /// SignalR Hub để đẩy cập nhật điểm danh realtime cho frontend.
    /// Client kết nối vào hub này để nhận thông báo khi có học sinh điểm danh.
    /// </summary>
    public class AttendanceHub : Hub
    {
        // Client gọi hàm này để join vào nhóm theo lớp
        public async Task JoinClassGroup(string lopId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"lop-{lopId}");
        }

        public async Task LeaveClassGroup(string lopId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"lop-{lopId}");
        }
    }
}
