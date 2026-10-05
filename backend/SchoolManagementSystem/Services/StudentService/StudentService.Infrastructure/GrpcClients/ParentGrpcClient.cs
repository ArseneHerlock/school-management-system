using Grpc.Core;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem.Contracts.Protos;
using StudentService.Application.Interfaces;

namespace StudentService.Infrastructure.GrpcClients;

public class ParentGrpcClient : IParentGrpcClient
{
    private readonly ParentProtoService.ParentProtoServiceClient _client;
    private readonly ILogger<ParentGrpcClient> _logger;

    public ParentGrpcClient(ParentProtoService.ParentProtoServiceClient client, ILogger<ParentGrpcClient> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<ParentGrpcDto?> GetParentByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _client.GetParentByIdAsync(
                new GetParentByIdRequest { Id = id },
                cancellationToken: cancellationToken);

            return new ParentGrpcDto
            {
                Id = response.Id,
                HoTen = response.HoTen,
                SoDienThoai = response.SoDienThoai,
                TaiKhoanId = string.IsNullOrEmpty(response.TaiKhoanId) ? null : response.TaiKhoanId
            };
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _logger.LogWarning("Phụ huynh với Id {Id} không tồn tại trên ParentService.", id);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gọi gRPC GetParentById cho Id: {Id}", id);
            throw;
        }
    }

    public async Task<IDictionary<string, ParentGrpcDto>> GetParentsByIdsAsync(IEnumerable<string> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        if (!idList.Any())
        {
            return new Dictionary<string, ParentGrpcDto>();
        }

        try
        {
            var request = new GetParentsByIdsRequest();
            request.Ids.AddRange(idList);

            var response = await _client.GetParentsByIdsAsync(request, cancellationToken: cancellationToken);

            var result = new Dictionary<string, ParentGrpcDto>();
            foreach (var p in response.Parents)
            {
                result[p.Id] = new ParentGrpcDto
                {
                    Id = p.Id,
                    HoTen = p.HoTen,
                    SoDienThoai = p.SoDienThoai,
                    TaiKhoanId = string.IsNullOrEmpty(p.TaiKhoanId) ? null : p.TaiKhoanId
                };
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Không thể kết nối đến ParentService qua gRPC ({Message}). Trả về thông tin liên kết cơ bản.", ex.Message);
            return new Dictionary<string, ParentGrpcDto>();
        }
    }

    public async Task<bool> CheckParentExistsAsync(string id, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _client.CheckParentExistsAsync(
                new CheckParentExistsRequest { Id = id },
                cancellationToken: cancellationToken);

            return response.Exists;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gọi gRPC CheckParentExists cho Id: {Id}", id);
            throw;
        }
    }
}
