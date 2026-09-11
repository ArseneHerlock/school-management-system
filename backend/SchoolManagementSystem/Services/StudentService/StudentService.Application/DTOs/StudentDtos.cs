namespace StudentService.Application.DTOs;

public class StudentDto
{
    public string Id { get; set; } = string.Empty;
    public string TenHocSinh { get; set; } = string.Empty;
    public DateTime NgaySinh { get; set; }
    public string GioiTinh { get; set; } = string.Empty;
    public string DiaChi { get; set; } = string.Empty;
    public string? LopId { get; set; }
    public string TrangThaiHoc { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateStudentDto
{
    public string? Id { get; set; }
    public string TenHocSinh { get; set; } = string.Empty;
    public DateTime NgaySinh { get; set; }
    public string GioiTinh { get; set; } = string.Empty;
    public string DiaChi { get; set; } = string.Empty;
    public string? LopId { get; set; }
    public string TrangThaiHoc { get; set; } = "Đang học";
}

public class UpdateStudentDto
{
    public string TenHocSinh { get; set; } = string.Empty;
    public DateTime NgaySinh { get; set; }
    public string GioiTinh { get; set; } = string.Empty;
    public string DiaChi { get; set; } = string.Empty;
    public string? LopId { get; set; }
    public string TrangThaiHoc { get; set; } = string.Empty;
}
