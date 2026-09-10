namespace NewsService.Domain.Enums;

/// <summary>Trạng thái của tin tức</summary>
public enum TrangThaiTinTuc
{
    /// <summary>Bản nháp — chưa công bố</summary>
    Nhap = 0,

    /// <summary>Đã xuất bản — hiển thị cho người dùng</summary>
    DaXuatBan = 1,

    /// <summary>Đã xóa (soft delete)</summary>
    DaXoa = 2
}
