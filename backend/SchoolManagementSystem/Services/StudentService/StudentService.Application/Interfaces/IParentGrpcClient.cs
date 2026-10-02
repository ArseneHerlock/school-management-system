namespace StudentService.Application.Interfaces;

public class ParentGrpcDto
{
    public string Id { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string? TaiKhoanId { get; set; }
}

public interface IParentGrpcClient
{
    Task<ParentGrpcDto?> GetParentByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<IDictionary<string, ParentGrpcDto>> GetParentsByIdsAsync(IEnumerable<string> ids, CancellationToken cancellationToken = default);
    Task<bool> CheckParentExistsAsync(string id, CancellationToken cancellationToken = default);
}
