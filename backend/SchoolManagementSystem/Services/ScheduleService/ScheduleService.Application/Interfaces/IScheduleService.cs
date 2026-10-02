using ScheduleService.Application.DTOs;

namespace ScheduleService.Application.Interfaces;

public interface IScheduleService
{
    /// <summary>
    /// Lấy danh sách lịch trình với bộ lọc chung
    /// </summary>
    Task<List<ScheduleDto>> GetAllAsync(ScheduleFilterDto filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy toàn bộ lịch trình dành riêng cho Quản trị viên (bao gồm chờ duyệt, đã duyệt, từ chối, mọi loại sự kiện)
    /// </summary>
    Task<List<ScheduleDto>> GetForAdminAsync(ScheduleFilterDto filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy lịch trình dành cho Giáo viên (sự kiện đã duyệt, sự kiện của lớp, cuộc họp, công tác, sự kiện do chính giáo viên tạo)
    /// </summary>
    Task<List<ScheduleDto>> GetForTeacherAsync(string teacherId, string? lopId, ScheduleFilterDto filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy lịch trình dành cho Phụ huynh (CHỈ ĐƯỢC XEM TIẾT HỌC VÀ SỰ KIỆN Ở TRƯỜNG ĐÃ ĐƯỢC DUYỆT)
    /// </summary>
    Task<List<ScheduleDto>> GetForParentAsync(string? lopId, ScheduleFilterDto filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy danh sách sự kiện đang chờ Admin phê duyệt
    /// </summary>
    Task<List<ScheduleDto>> GetPendingApprovalAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Xem chi tiết một sự kiện/tiết học theo ID
    /// </summary>
    Task<ScheduleDto> GetByIdAsync(string id, string? role = null, string? lopId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Thêm sự kiện mới (Admin tạo tự động duyệt, Giáo viên tạo sẽ ở trạng thái Pending)
    /// </summary>
    Task<ScheduleDto> CreateAsync(CreateScheduleDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cập nhật thông tin sự kiện
    /// </summary>
    Task<ScheduleDto> UpdateAsync(string id, UpdateScheduleDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Xóa sự kiện
    /// </summary>
    Task<bool> DeleteAsync(string id, string userId, string userRole, CancellationToken cancellationToken = default);

    /// <summary>
    /// Admin phê duyệt sự kiện
    /// </summary>
    Task<ScheduleDto> ApproveAsync(string id, ApproveScheduleDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Admin từ chối sự kiện kèm lý do
    /// </summary>
    Task<ScheduleDto> RejectAsync(string id, RejectScheduleDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Thống kê sự kiện theo tháng (Hoạt động, Họp, Kiểm tra, Lễ/nghỉ, Nhắc nhở...)
    /// </summary>
    Task<MonthlyStatisticsDto> GetMonthlyStatisticsAsync(int thang, int nam, string? lopId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy danh sách sự kiện sắp tới trong N ngày (mặc định 7 ngày)
    /// </summary>
    Task<List<UpcomingScheduleItemDto>> GetUpcomingAsync(int days = 7, string? role = null, string? lopId = null, CancellationToken cancellationToken = default);
}
