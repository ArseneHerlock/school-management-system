namespace NewsService.Application.DTOs;

public record MediaDto
{
    public Guid Id { get; init; }
    public Guid TinTucId { get; init; }
    public string TenFile { get; init; } = string.Empty;
    public string DuongDan { get; init; } = string.Empty;
    public string KieuFile { get; init; } = string.Empty;
    public long KichThuoc { get; init; }
    public DateTime NgayTai { get; init; }
}
