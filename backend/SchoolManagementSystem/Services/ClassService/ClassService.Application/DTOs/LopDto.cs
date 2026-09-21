namespace ClassService.Application.DTOs
{
    public class LopDto
    {
        public Guid Id { get; set; }
        public string TenLop { get; set; } = string.Empty;
        public int SiSo { get; set; }
        public string NamHoc { get; set; } = string.Empty;
        public Guid GiaoVienChuNhiemId { get; set; }
        public Guid KhoiId { get; set; }
    }

    public class CreateLopDto
    {
        public string TenLop { get; set; } = string.Empty;
        public int SiSo { get; set; }
        public string NamHoc { get; set; } = string.Empty;
        public Guid GiaoVienChuNhiemId { get; set; }
        public Guid KhoiId { get; set; }
    }

    public class UpdateLopDto
    {
        public string TenLop { get; set; } = string.Empty;
        public int SiSo { get; set; }
        public string NamHoc { get; set; } = string.Empty;
        public Guid GiaoVienChuNhiemId { get; set; }
        public Guid KhoiId { get; set; }
    }

    public class AddHocSinhLopDto
    {
        public Guid HocSinhId { get; set; }
    }
}
