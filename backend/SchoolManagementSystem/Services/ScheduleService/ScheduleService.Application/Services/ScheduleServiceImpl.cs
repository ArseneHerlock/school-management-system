using Microsoft.EntityFrameworkCore;
using ScheduleService.Application.DTOs;
using ScheduleService.Application.Exceptions;
using ScheduleService.Application.Interfaces;
using ScheduleService.Domain.Entities;
using ScheduleService.Domain.Enums;

namespace ScheduleService.Application.Services;

public class ScheduleServiceImpl : IScheduleService
{
    private readonly IScheduleDbContext _context;

    public ScheduleServiceImpl(IScheduleDbContext context)
    {
        _context = context;
    }

    public async Task<List<ScheduleDto>> GetAllAsync(ScheduleFilterDto filter, CancellationToken cancellationToken = default)
    {
        var role = filter.Role?.Trim().ToLowerInvariant();
        if (role == "parent" || role == "phuhuynh")
        {
            return await GetForParentAsync(filter.LopId, filter, cancellationToken);
        }
        if (role == "teacher" || role == "giaovien")
        {
            return await GetForTeacherAsync(filter.UserId ?? string.Empty, filter.LopId, filter, cancellationToken);
        }
        if (role == "admin" || role == "quantri")
        {
            return await GetForAdminAsync(filter, cancellationToken);
        }

        var query = ApplyCommonFilters(_context.LichTrinhs.AsNoTracking(), filter);
        var entities = await query.OrderBy(x => x.Ngay).ThenBy(x => x.GioBatDau).ToListAsync(cancellationToken);
        return entities.Select(MapToDto).ToList();
    }

    public async Task<List<ScheduleDto>> GetForAdminAsync(ScheduleFilterDto filter, CancellationToken cancellationToken = default)
    {
        // Admin xem được tất cả mọi lịch trình, mọi loại sự kiện và mọi trạng thái
        var query = ApplyCommonFilters(_context.LichTrinhs.AsNoTracking(), filter);
        var entities = await query.OrderBy(x => x.Ngay).ThenBy(x => x.GioBatDau).ToListAsync(cancellationToken);
        return entities.Select(MapToDto).ToList();
    }

    public async Task<List<ScheduleDto>> GetForTeacherAsync(string teacherId, string? lopId, ScheduleFilterDto filter, CancellationToken cancellationToken = default)
    {
        // Giáo viên xem được:
        // 1. Tất cả sự kiện đã duyệt (Approved)
        // 2. Sự kiện do chính giáo viên đó tạo (dù đang Pending hoặc Rejected)
        var query = _context.LichTrinhs.AsNoTracking().Where(x => 
            x.TrangThai == TrangThaiDuyet.Approved || 
            (!string.IsNullOrEmpty(teacherId) && x.NguoiTaoId == teacherId));

        if (!string.IsNullOrWhiteSpace(lopId))
        {
            query = query.Where(x => x.LopId == lopId || x.IsToanTruong || string.IsNullOrEmpty(x.LopId));
        }

        query = ApplyCommonFilters(query, filter);
        var entities = await query.OrderBy(x => x.Ngay).ThenBy(x => x.GioBatDau).ToListAsync(cancellationToken);
        return entities.Select(MapToDto).ToList();
    }

    public async Task<List<ScheduleDto>> GetForParentAsync(string? lopId, ScheduleFilterDto filter, CancellationToken cancellationToken = default)
    {
        // YÊU CẦU: Phụ huynh CHỈ ĐƯỢC XEM CÁC TIẾT HỌC VÀ SỰ KIỆN Ở TRƯỜNG ĐÃ ĐƯỢC ADMIN DUYỆT
        // 1. Phải là Approved
        // 2. Chỉ thuộc các loại: TietHoc (Tiết học), HoatDong (Sự kiện/hoạt động ở trường), LeNghi (Lễ/nghỉ)
        // 3. Phải thuộc lớp của con hoặc sự kiện toàn trường
        var allowedTypes = new[] { LoaiSuKien.TietHoc, LoaiSuKien.HoatDong, LoaiSuKien.LeNghi };

        var query = _context.LichTrinhs.AsNoTracking()
            .Where(x => x.TrangThai == TrangThaiDuyet.Approved)
            .Where(x => allowedTypes.Contains(x.LoaiSuKien));

        if (!string.IsNullOrWhiteSpace(lopId))
        {
            query = query.Where(x => x.LopId == lopId || x.IsToanTruong);
        }
        else
        {
            query = query.Where(x => x.IsToanTruong);
        }

        query = ApplyCommonFilters(query, filter);
        var entities = await query.OrderBy(x => x.Ngay).ThenBy(x => x.GioBatDau).ToListAsync(cancellationToken);
        return entities.Select(MapToDto).ToList();
    }

    public async Task<List<ScheduleDto>> GetPendingApprovalAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _context.LichTrinhs.AsNoTracking()
            .Where(x => x.TrangThai == TrangThaiDuyet.Pending)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        return entities.Select(MapToDto).ToList();
    }

    public async Task<ScheduleDto> GetByIdAsync(string id, string? role = null, string? lopId = null, CancellationToken cancellationToken = default)
    {
        var entity = await _context.LichTrinhs.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity == null)
        {
            throw new NotFoundException(nameof(LichTrinh), id);
        }

        var normalizedRole = role?.Trim().ToLowerInvariant();
        if (normalizedRole == "parent" || normalizedRole == "phuhuynh")
        {
            // Kiểm tra quyền của phụ huynh
            var allowedTypes = new[] { LoaiSuKien.TietHoc, LoaiSuKien.HoatDong, LoaiSuKien.LeNghi };
            if (entity.TrangThai != TrangThaiDuyet.Approved || !allowedTypes.Contains(entity.LoaiSuKien))
            {
                throw new NotFoundException("Phụ huynh chỉ được xem các tiết học và sự kiện ở trường đã được duyệt.");
            }

            if (!string.IsNullOrEmpty(lopId) && !entity.IsToanTruong && entity.LopId != lopId)
            {
                throw new NotFoundException("Sự kiện này không thuộc lớp của bé.");
            }
        }

        return MapToDto(entity);
    }

    public async Task<ScheduleDto> CreateAsync(CreateScheduleDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.TieuDe))
        {
            throw new ValidationException("Tiêu đề sự kiện hoặc tiết học không được để trống.");
        }

        var entity = new LichTrinh
        {
            Id = Guid.NewGuid().ToString(),
            TieuDe = dto.TieuDe.Trim(),
            MoTa = dto.MoTa?.Trim(),
            LoaiSuKien = dto.LoaiSuKien,
            Ngay = dto.Ngay,
            GioBatDau = dto.GioBatDau?.Trim(),
            GioKetThuc = dto.GioKetThuc?.Trim(),
            DiaDiem = dto.DiaDiem?.Trim(),
            LopId = dto.LopId?.Trim(),
            TenLop = dto.TenLop?.Trim(),
            IsToanTruong = dto.IsToanTruong,
            NguoiTaoId = dto.NguoiTaoId?.Trim() ?? string.Empty,
            TenNguoiTao = dto.TenNguoiTao?.Trim() ?? string.Empty,
            VaiTroNguoiTao = dto.VaiTroNguoiTao?.Trim() ?? "GiaoVien",
            GhiChu = dto.GhiChu?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        // YÊU CẦU: Admin thêm sự kiện thì được duyệt ngay. Giáo viên thêm thì bắt buộc phải chờ Admin duyệt (Pending)
        var role = entity.VaiTroNguoiTao.ToLowerInvariant();
        if (role == "admin" || role == "quantri")
        {
            entity.TrangThai = TrangThaiDuyet.Approved;
            entity.NguoiDuyetId = entity.NguoiTaoId;
            entity.TenNguoiDuyet = entity.TenNguoiTao;
            entity.NgayDuyet = DateTime.UtcNow;
        }
        else
        {
            entity.TrangThai = TrangThaiDuyet.Pending;
        }

        _context.LichTrinhs.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<ScheduleDto> UpdateAsync(string id, UpdateScheduleDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _context.LichTrinhs.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity == null)
        {
            throw new NotFoundException(nameof(LichTrinh), id);
        }

        if (string.IsNullOrWhiteSpace(dto.TieuDe))
        {
            throw new ValidationException("Tiêu đề không được để trống.");
        }

        var updaterRole = dto.VaiTroNguoiCapNhat?.Trim().ToLowerInvariant() ?? "giaovien";

        // Kiểm tra quyền chỉnh sửa
        if (updaterRole != "admin" && updaterRole != "quantri" && entity.NguoiTaoId != dto.NguoiCapNhatId)
        {
            throw new ValidationException("Chỉ người tạo hoặc Quản trị viên mới có quyền cập nhật sự kiện này.");
        }

        entity.TieuDe = dto.TieuDe.Trim();
        entity.MoTa = dto.MoTa?.Trim();
        entity.LoaiSuKien = dto.LoaiSuKien;
        entity.Ngay = dto.Ngay;
        entity.GioBatDau = dto.GioBatDau?.Trim();
        entity.GioKetThuc = dto.GioKetThuc?.Trim();
        entity.DiaDiem = dto.DiaDiem?.Trim();
        entity.LopId = dto.LopId?.Trim();
        entity.TenLop = dto.TenLop?.Trim();
        entity.IsToanTruong = dto.IsToanTruong;
        entity.GhiChu = dto.GhiChu?.Trim();
        entity.UpdatedAt = DateTime.UtcNow;

        // Nếu giáo viên cập nhật sự kiện, chuyển lại trạng thái chờ duyệt
        if (updaterRole != "admin" && updaterRole != "quantri")
        {
            entity.TrangThai = TrangThaiDuyet.Pending;
            entity.NguoiDuyetId = null;
            entity.TenNguoiDuyet = null;
            entity.NgayDuyet = null;
            entity.LyDoTuChoi = null;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return MapToDto(entity);
    }

    public async Task<bool> DeleteAsync(string id, string userId, string userRole, CancellationToken cancellationToken = default)
    {
        var entity = await _context.LichTrinhs.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity == null)
        {
            throw new NotFoundException(nameof(LichTrinh), id);
        }

        var normalizedRole = userRole.Trim().ToLowerInvariant();
        if (normalizedRole != "admin" && normalizedRole != "quantri" && entity.NguoiTaoId != userId)
        {
            throw new ValidationException("Chỉ người tạo hoặc Quản trị viên mới có quyền xóa sự kiện này.");
        }

        _context.LichTrinhs.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<ScheduleDto> ApproveAsync(string id, ApproveScheduleDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _context.LichTrinhs.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity == null)
        {
            throw new NotFoundException(nameof(LichTrinh), id);
        }

        entity.TrangThai = TrangThaiDuyet.Approved;
        entity.NguoiDuyetId = dto.NguoiDuyetId.Trim();
        entity.TenNguoiDuyet = dto.TenNguoiDuyet.Trim();
        entity.NgayDuyet = DateTime.UtcNow;
        entity.LyDoTuChoi = null;

        if (!string.IsNullOrWhiteSpace(dto.GhiChu))
        {
            entity.GhiChu = dto.GhiChu.Trim();
        }

        entity.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return MapToDto(entity);
    }

    public async Task<ScheduleDto> RejectAsync(string id, RejectScheduleDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await _context.LichTrinhs.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity == null)
        {
            throw new NotFoundException(nameof(LichTrinh), id);
        }

        if (string.IsNullOrWhiteSpace(dto.LyDoTuChoi))
        {
            throw new ValidationException("Vui lòng nhập lý do từ chối phê duyệt.");
        }

        entity.TrangThai = TrangThaiDuyet.Rejected;
        entity.LyDoTuChoi = dto.LyDoTuChoi.Trim();
        entity.NguoiDuyetId = dto.NguoiDuyetId.Trim();
        entity.TenNguoiDuyet = dto.TenNguoiDuyet.Trim();
        entity.NgayDuyet = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return MapToDto(entity);
    }

    public async Task<MonthlyStatisticsDto> GetMonthlyStatisticsAsync(int thang, int nam, string? lopId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.LichTrinhs.AsNoTracking()
            .Where(x => x.Ngay.Year == nam && x.Ngay.Month == thang);

        if (!string.IsNullOrWhiteSpace(lopId))
        {
            query = query.Where(x => x.LopId == lopId || x.IsToanTruong);
        }

        var list = await query.ToListAsync(cancellationToken);

        return new MonthlyStatisticsDto
        {
            Thang = thang,
            Nam = nam,
            TongSo = list.Count,
            SoHoatDong = list.Count(x => x.LoaiSuKien == LoaiSuKien.HoatDong),
            SoHop = list.Count(x => x.LoaiSuKien == LoaiSuKien.Hop),
            SoKiemTra = list.Count(x => x.LoaiSuKien == LoaiSuKien.KiemTra),
            SoLeNghi = list.Count(x => x.LoaiSuKien == LoaiSuKien.LeNghi),
            SoNhacNho = list.Count(x => x.LoaiSuKien == LoaiSuKien.NhacNho),
            SoTietHoc = list.Count(x => x.LoaiSuKien == LoaiSuKien.TietHoc),
            SoChoDuyet = list.Count(x => x.TrangThai == TrangThaiDuyet.Pending),
            SoDaDuyet = list.Count(x => x.TrangThai == TrangThaiDuyet.Approved)
        };
    }

    public async Task<List<UpcomingScheduleItemDto>> GetUpcomingAsync(int days = 7, string? role = null, string? lopId = null, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var endDate = today.AddDays(days);

        var query = _context.LichTrinhs.AsNoTracking()
            .Where(x => x.Ngay >= today && x.Ngay <= endDate);

        var normalizedRole = role?.Trim().ToLowerInvariant();
        if (normalizedRole == "parent" || normalizedRole == "phuhuynh")
        {
            var allowedTypes = new[] { LoaiSuKien.TietHoc, LoaiSuKien.HoatDong, LoaiSuKien.LeNghi };
            query = query.Where(x => x.TrangThai == TrangThaiDuyet.Approved && allowedTypes.Contains(x.LoaiSuKien));
            if (!string.IsNullOrWhiteSpace(lopId))
            {
                query = query.Where(x => x.LopId == lopId || x.IsToanTruong);
            }
        }
        else
        {
            query = query.Where(x => x.TrangThai == TrangThaiDuyet.Approved);
            if (!string.IsNullOrWhiteSpace(lopId))
            {
                query = query.Where(x => x.LopId == lopId || x.IsToanTruong || string.IsNullOrEmpty(x.LopId));
            }
        }

        var list = await query.OrderBy(x => x.Ngay).ThenBy(x => x.GioBatDau).ToListAsync(cancellationToken);

        return list.Select(x =>
        {
            var diffDays = x.Ngay.DayNumber - today.DayNumber;
            string relTime;
            if (diffDays == 0) relTime = $"Hôm nay · {x.GioBatDau ?? "Cả ngày"}";
            else if (diffDays == 1) relTime = $"Ngày mai · {x.GioBatDau ?? "Cả ngày"}";
            else relTime = $"{diffDays} ngày nữa · {x.GioBatDau ?? "Cả ngày"}";

            return new UpcomingScheduleItemDto
            {
                Id = x.Id,
                TieuDe = x.TieuDe,
                LoaiSuKien = x.LoaiSuKien,
                TenLoaiSuKien = GetTenLoaiSuKien(x.LoaiSuKien),
                Ngay = x.Ngay,
                GioBatDau = x.GioBatDau,
                RelativeTime = relTime,
                DiaDiem = x.DiaDiem,
                TenLop = x.TenLop
            };
        }).ToList();
    }

    private static IQueryable<LichTrinh> ApplyCommonFilters(IQueryable<LichTrinh> query, ScheduleFilterDto filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var keyword = filter.Search.Trim().ToLower();
            query = query.Where(x => 
                x.TieuDe.ToLower().Contains(keyword) || 
                (x.MoTa != null && x.MoTa.ToLower().Contains(keyword)) ||
                (x.DiaDiem != null && x.DiaDiem.ToLower().Contains(keyword)) ||
                (x.TenLop != null && x.TenLop.ToLower().Contains(keyword)));
        }

        if (filter.FromDate.HasValue)
        {
            query = query.Where(x => x.Ngay >= filter.FromDate.Value);
        }

        if (filter.ToDate.HasValue)
        {
            query = query.Where(x => x.Ngay <= filter.ToDate.Value);
        }

        if (filter.Thang.HasValue)
        {
            query = query.Where(x => x.Ngay.Month == filter.Thang.Value);
        }

        if (filter.Nam.HasValue)
        {
            query = query.Where(x => x.Ngay.Year == filter.Nam.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.LopId))
        {
            query = query.Where(x => x.LopId == filter.LopId || x.IsToanTruong);
        }

        if (filter.LoaiSuKien.HasValue)
        {
            query = query.Where(x => x.LoaiSuKien == filter.LoaiSuKien.Value);
        }

        if (filter.TrangThai.HasValue)
        {
            query = query.Where(x => x.TrangThai == filter.TrangThai.Value);
        }

        return query;
    }

    private static ScheduleDto MapToDto(LichTrinh entity)
    {
        return new ScheduleDto
        {
            Id = entity.Id,
            TieuDe = entity.TieuDe,
            MoTa = entity.MoTa,
            LoaiSuKien = entity.LoaiSuKien,
            TenLoaiSuKien = GetTenLoaiSuKien(entity.LoaiSuKien),
            Ngay = entity.Ngay,
            GioBatDau = entity.GioBatDau,
            GioKetThuc = entity.GioKetThuc,
            DiaDiem = entity.DiaDiem,
            LopId = entity.LopId,
            TenLop = entity.TenLop,
            IsToanTruong = entity.IsToanTruong,
            NguoiTaoId = entity.NguoiTaoId,
            TenNguoiTao = entity.TenNguoiTao,
            VaiTroNguoiTao = entity.VaiTroNguoiTao,
            TrangThai = entity.TrangThai,
            TenTrangThai = GetTenTrangThai(entity.TrangThai),
            NguoiDuyetId = entity.NguoiDuyetId,
            TenNguoiDuyet = entity.TenNguoiDuyet,
            NgayDuyet = entity.NgayDuyet,
            LyDoTuChoi = entity.LyDoTuChoi,
            GhiChu = entity.GhiChu,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }

    private static string GetTenLoaiSuKien(LoaiSuKien loai) => loai switch
    {
        LoaiSuKien.HoatDong => "Hoạt động",
        LoaiSuKien.Hop => "Họp",
        LoaiSuKien.KiemTra => "Kiểm tra",
        LoaiSuKien.LeNghi => "Lễ / nghỉ",
        LoaiSuKien.NhacNho => "Nhắc nhở",
        LoaiSuKien.TietHoc => "Tiết học",
        _ => "Khác"
    };

    private static string GetTenTrangThai(TrangThaiDuyet trangThai) => trangThai switch
    {
        TrangThaiDuyet.Pending => "Chờ duyệt",
        TrangThaiDuyet.Approved => "Đã duyệt",
        TrangThaiDuyet.Rejected => "Từ chối",
        _ => "Không xác định"
    };
}
