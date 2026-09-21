namespace ClassService.Domain.Entities
{
    public class HocSinhLop
    {
        public Guid Id { get; set; }
        public Guid HocSinhId { get; set; }
        public Guid LopId { get; set; }
        public DateTime NgayVaoLop { get; set; }

        public Lop? Lop { get; set; }
    }
}
