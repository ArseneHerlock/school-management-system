namespace ScheduleService.Domain.Enums;

public enum TrangThaiDuyet
{
    Pending = 0,    // Chờ phê duyệt (Khi giáo viên thêm sự kiện)
    Approved = 1,   // Đã phê duyệt (Admin duyệt hoặc Admin tự thêm)
    Rejected = 2    // Từ chối phê duyệt
}
