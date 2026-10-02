using Grpc.Core;
using ScheduleService.Application.DTOs;
using ScheduleService.Application.Interfaces;
using SchoolManagementSystem.Contracts.Protos;

namespace ScheduleService.API.GrpcServices;

public class ScheduleGrpcService : ScheduleGrpc.ScheduleGrpcBase
{
    private readonly IScheduleService _scheduleService;
    private readonly ILogger<ScheduleGrpcService> _logger;

    public ScheduleGrpcService(IScheduleService scheduleService, ILogger<ScheduleGrpcService> logger)
    {
        _scheduleService = scheduleService;
        _logger = logger;
    }

    public override async Task<ScheduleModel> GetScheduleById(GetScheduleByIdRequest request, ServerCallContext context)
    {
        try
        {
            var dto = await _scheduleService.GetByIdAsync(
                request.Id,
                string.IsNullOrEmpty(request.Role) ? null : request.Role,
                string.IsNullOrEmpty(request.LopId) ? null : request.LopId,
                context.CancellationToken);

            return MapToProto(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy thông tin lịch trình qua gRPC: {Id}", request.Id);
            throw new RpcException(new Status(StatusCode.NotFound, ex.Message));
        }
    }

    public override async Task<GetSchedulesResponse> GetSchedules(GetSchedulesRequest request, ServerCallContext context)
    {
        try
        {
            DateOnly? fromDate = null;
            if (!string.IsNullOrEmpty(request.FromDate) && DateOnly.TryParse(request.FromDate, out var fDate))
            {
                fromDate = fDate;
            }

            DateOnly? toDate = null;
            if (!string.IsNullOrEmpty(request.ToDate) && DateOnly.TryParse(request.ToDate, out var tDate))
            {
                toDate = tDate;
            }

            var filter = new ScheduleFilterDto
            {
                Role = string.IsNullOrEmpty(request.Role) ? null : request.Role,
                UserId = string.IsNullOrEmpty(request.UserId) ? null : request.UserId,
                LopId = string.IsNullOrEmpty(request.LopId) ? null : request.LopId,
                FromDate = fromDate,
                ToDate = toDate,
                Thang = request.Thang > 0 ? request.Thang : null,
                Nam = request.Nam > 0 ? request.Nam : null
            };

            var list = await _scheduleService.GetAllAsync(filter, context.CancellationToken);

            var response = new GetSchedulesResponse();
            response.Schedules.AddRange(list.Select(MapToProto));
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi truy vấn danh sách lịch trình qua gRPC.");
            throw new RpcException(new Status(StatusCode.Internal, ex.Message));
        }
    }

    public override async Task<GetUpcomingSchedulesResponse> GetUpcomingSchedules(GetUpcomingSchedulesRequest request, ServerCallContext context)
    {
        try
        {
            var days = request.Days > 0 ? request.Days : 7;
            var list = await _scheduleService.GetUpcomingAsync(
                days,
                string.IsNullOrEmpty(request.Role) ? null : request.Role,
                string.IsNullOrEmpty(request.LopId) ? null : request.LopId,
                context.CancellationToken);

            var response = new GetUpcomingSchedulesResponse();
            response.Items.AddRange(list.Select(x => new UpcomingScheduleModel
            {
                Id = x.Id,
                TieuDe = x.TieuDe,
                LoaiSuKien = (int)x.LoaiSuKien,
                TenLoaiSuKien = x.TenLoaiSuKien,
                Ngay = x.Ngay.ToString("yyyy-MM-dd"),
                GioBatDau = x.GioBatDau ?? string.Empty,
                RelativeTime = x.RelativeTime,
                DiaDiem = x.DiaDiem ?? string.Empty,
                TenLop = x.TenLop ?? string.Empty
            }));
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy sự kiện sắp tới qua gRPC.");
            throw new RpcException(new Status(StatusCode.Internal, ex.Message));
        }
    }

    private static ScheduleModel MapToProto(ScheduleDto dto)
    {
        return new ScheduleModel
        {
            Id = dto.Id,
            TieuDe = dto.TieuDe,
            MoTa = dto.MoTa ?? string.Empty,
            LoaiSuKien = (int)dto.LoaiSuKien,
            TenLoaiSuKien = dto.TenLoaiSuKien,
            Ngay = dto.Ngay.ToString("yyyy-MM-dd"),
            GioBatDau = dto.GioBatDau ?? string.Empty,
            GioKetThuc = dto.GioKetThuc ?? string.Empty,
            DiaDiem = dto.DiaDiem ?? string.Empty,
            LopId = dto.LopId ?? string.Empty,
            TenLop = dto.TenLop ?? string.Empty,
            IsToanTruong = dto.IsToanTruong,
            NguoiTaoId = dto.NguoiTaoId,
            TenNguoiTao = dto.TenNguoiTao,
            VaiTroNguoiTao = dto.VaiTroNguoiTao,
            TrangThai = (int)dto.TrangThai,
            TenTrangThai = dto.TenTrangThai,
            NguoiDuyetId = dto.NguoiDuyetId ?? string.Empty,
            TenNguoiDuyet = dto.TenNguoiDuyet ?? string.Empty,
            NgayDuyet = dto.NgayDuyet?.ToString("o") ?? string.Empty,
            LyDoTuChoi = dto.LyDoTuChoi ?? string.Empty
        };
    }
}
