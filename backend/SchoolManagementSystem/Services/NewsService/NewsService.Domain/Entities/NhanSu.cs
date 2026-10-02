using NewsService.Domain.Common;

namespace NewsService.Domain.Entities;

/// <summary>
/// Thực thể tham chiếu từ AuthService.
/// Được đồng bộ qua message broker (RabbitMQ) khi có thay đổi bên AuthService.
/// </summary>
public class NhanSu : Entity
{
    public string HoTen { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string ChucVu { get; private set; } = string.Empty;

    private NhanSu() { }

    public static NhanSu Tao(Guid id, string hoTen, string email, string chucVu)
    {
        return new NhanSu
        {
            Id = id,
            HoTen = hoTen,
            Email = email,
            ChucVu = chucVu
        };
    }

    public void CapNhat(string hoTen, string email, string chucVu)
    {
        HoTen = hoTen;
        Email = email;
        ChucVu = chucVu;
    }
}
