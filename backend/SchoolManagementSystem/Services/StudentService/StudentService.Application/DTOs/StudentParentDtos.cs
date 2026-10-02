namespace StudentService.Application.DTOs;

public class AssignParentDto
{
    public string ParentId { get; set; } = string.Empty;
    public string QuanHe { get; set; } = "Người giám hộ";
    public bool LaLienHeChinh { get; set; } = false;
}

public class ParentOfStudentDto
{
    public string ParentId { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string? TaiKhoanId { get; set; }
    public string QuanHe { get; set; } = string.Empty;
    public bool LaLienHeChinh { get; set; }
    public DateTime LinkedAt { get; set; }
}

public class StudentOfParentDto
{
    public string StudentId { get; set; } = string.Empty;
    public string TenHocSinh { get; set; } = string.Empty;
    public DateTime NgaySinh { get; set; }
    public string GioiTinh { get; set; } = string.Empty;
    public string DiaChi { get; set; } = string.Empty;
    public string? LopId { get; set; }
    public string TrangThaiHoc { get; set; } = string.Empty;
    public string QuanHe { get; set; } = string.Empty;
    public bool LaLienHeChinh { get; set; }
    public DateTime LinkedAt { get; set; }
}
