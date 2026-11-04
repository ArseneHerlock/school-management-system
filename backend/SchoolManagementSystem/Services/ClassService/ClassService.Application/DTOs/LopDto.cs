namespace ClassService.Application.DTOs
{
    public class LopDto
    {
        public Guid Id { get; set; }
        public string TenLop { get; set; } = string.Empty;
        public int SiSo { get; set; }
        public string NamHoc { get; set; } = string.Empty;
        public Guid GiaoVienChuNhiemId { get; set; }
        public Guid? GiaoVienPhuId { get; set; }
        public Guid KhoiId { get; set; }
        public int SiSoThucTe { get; set; }
        public string? TenKhoi { get; set; }
        public string? TenGiaoVienChuNhiem { get; set; }
        public string? TenGiaoVienPhu { get; set; }
    }

    public class PagedLopResult
    {
        public List<LopDto> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    }

    public class CreateLopDto
    {
        public string TenLop { get; set; } = string.Empty;
        public int SiSo { get; set; }
        public string NamHoc { get; set; } = string.Empty;
        public Guid GiaoVienChuNhiemId { get; set; }
        public Guid? GiaoVienPhuId { get; set; }
        public Guid KhoiId { get; set; }
    }

    public class UpdateLopDto
    {
        public string TenLop { get; set; } = string.Empty;
        public int SiSo { get; set; }
        public string NamHoc { get; set; } = string.Empty;
        public Guid GiaoVienChuNhiemId { get; set; }
        public Guid? GiaoVienPhuId { get; set; }
        public Guid KhoiId { get; set; }
    }

    public class AddHocSinhLopDto
    {
        public Guid HocSinhId { get; set; }
    }
}
