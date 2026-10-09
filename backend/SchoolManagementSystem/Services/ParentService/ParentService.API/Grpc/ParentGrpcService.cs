using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using ParentService.Application.Interfaces;
using SchoolManagementSystem.Contracts.Protos;

namespace ParentService.API.GrpcServices;

public class ParentGrpcService : ParentProtoService.ParentProtoServiceBase
{
    private readonly IParentDbContext _context;
    private readonly ILogger<ParentGrpcService> _logger;

    public ParentGrpcService(IParentDbContext context, ILogger<ParentGrpcService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public override async Task<ParentResponse> GetParentByAccountId(GetParentByAccountIdRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.AccountId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "AccountId is required."));

        var parent = await _context.PhuHuynhs
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.TaiKhoanId == request.AccountId, context.CancellationToken);

        if (parent == null)
            throw new RpcException(new Status(StatusCode.NotFound, "Không tìm thấy hồ sơ phụ huynh theo tài khoản."));

        return MapToProto(parent);
    }

    public override async Task<ParentResponse> GetParentById(GetParentByIdRequest request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC call GetParentById with ID: {Id}", request.Id);

        var parent = await _context.PhuHuynhs
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.Id, context.CancellationToken);

        if (parent == null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"Không tìm thấy phụ huynh với mã {request.Id}"));
        }

        return MapToProto(parent);
    }

    public override async Task<ParentListResponse> GetParentsByIds(GetParentsByIdsRequest request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC call GetParentsByIds with count: {Count}", request.Ids.Count);

        var ids = request.Ids.ToList();
        var parents = await _context.PhuHuynhs
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToListAsync(context.CancellationToken);

        var response = new ParentListResponse();
        foreach (var p in parents)
        {
            response.Parents.Add(MapToProto(p));
        }

        return response;
    }

    public override async Task<CheckParentExistsResponse> CheckParentExists(CheckParentExistsRequest request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC call CheckParentExists with ID: {Id}", request.Id);

        var exists = await _context.PhuHuynhs
            .AsNoTracking()
            .AnyAsync(p => p.Id == request.Id, context.CancellationToken);

        return new CheckParentExistsResponse
        {
            Exists = exists
        };
    }

    private static ParentResponse MapToProto(ParentService.Domain.Entities.PhuHuynh p) => new()
    {
        Id = p.Id,
        HoTen = p.HoTen,
        SoDienThoai = p.SoDienThoai,
        TaiKhoanId = p.TaiKhoanId ?? string.Empty,
        DiaChi = p.DiaChi ?? string.Empty,
        MoiQuanHe = p.MoiQuanHe ?? string.Empty,
        NgheNghiep = p.NgheNghiep ?? string.Empty,
        Email = p.Email ?? string.Empty,
        NoiLamViec = p.NoiLamViec ?? string.Empty,
        Cccd = p.CCCD ?? string.Empty,
        GioiTinh = p.GioiTinh ?? string.Empty
    };
}
