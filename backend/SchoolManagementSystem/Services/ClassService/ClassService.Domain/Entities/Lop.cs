namespace ClassService.Domain.Entities
{
    public class Lop
    {
        public Guid Id { get; set; }
        public string TenLop { get; set; } = string.Empty;
        public int SiSo { get; set; }
        public string NamHoc { get; set; } = string.Empty;
        public Guid GiaoVienChuNhiemId { get; set; }
        public Guid? GiaoVienPhuId { get; set; }
        public Guid KhoiId { get; set; }

        public ICollection<HocSinhLop> HocSinhLops { get; set; } = new List<HocSinhLop>();
    }
}
