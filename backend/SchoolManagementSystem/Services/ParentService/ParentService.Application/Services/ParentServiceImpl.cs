using Microsoft.EntityFrameworkCore;
using ParentService.Application.DTOs;
using ParentService.Application.Exceptions;
using ParentService.Application.Interfaces;
using ParentService.Domain.Entities;

namespace ParentService.Application.Services;

public class ParentServiceImpl : IParentService
{
    private readonly IParentDbContext _context;

    public ParentServiceImpl(IParentDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ParentDto>> GetAllAsync(string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        var query = _context.PhuHuynhs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(p => p.HoTen.ToLower().Contains(term)
                || p.SoDienThoai.Contains(term)
                || (p.Email != null && p.Email.ToLower().Contains(term))
                || (p.DiaChi != null && p.DiaChi.ToLower().Contains(term))
                || (p.MoiQuanHe != null && p.MoiQuanHe.ToLower().Contains(term))
                || (p.NgheNghiep != null && p.NgheNghiep.ToLower().Contains(term))
                || (p.CCCD != null && p.CCCD.Contains(term)));
        }

        var parents = await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

        return parents.Select(MapToDto);
    }

    public async Task<ParentDto?> GetByTaiKhoanIdAsync(string taiKhoanId, CancellationToken cancellationToken = default)
    {
        var parent = await _context.PhuHuynhs.AsNoTracking()
            .FirstOrDefaultAsync(p => p.TaiKhoanId == taiKhoanId, cancellationToken);
        return parent is null ? null : MapToDto(parent);
    }

    public async Task<ParentDto> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var parent = await _context.PhuHuynhs
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (parent == null)
        {
            throw new NotFoundException(nameof(PhuHuynh), id);
        }

        return MapToDto(parent);
    }

    public async Task<ParentDto> CreateAsync(CreateParentDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.HoTen))
        {
            throw new ValidationException("Họ tên phụ huynh không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(dto.SoDienThoai))
        {
            throw new ValidationException("Số điện thoại không được để trống.");
        }

        var id = string.IsNullOrWhiteSpace(dto.Id) ? Guid.NewGuid().ToString() : dto.Id.Trim();

        var exists = await _context.PhuHuynhs.AnyAsync(p => p.Id == id, cancellationToken);
        if (exists)
        {
            throw new ValidationException($"Phụ huynh với mã '{id}' đã tồn tại trong hệ thống.");
        }

        var parent = new PhuHuynh
        {
            Id = id,
            HoTen = dto.HoTen.Trim(),
            SoDienThoai = dto.SoDienThoai.Trim(),
            Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
            DiaChi = string.IsNullOrWhiteSpace(dto.DiaChi) ? null : dto.DiaChi.Trim(),
            MoiQuanHe = string.IsNullOrWhiteSpace(dto.MoiQuanHe) ? null : dto.MoiQuanHe.Trim(),
            NgheNghiep = string.IsNullOrWhiteSpace(dto.NgheNghiep) ? null : dto.NgheNghiep.Trim(),
            NoiLamViec = string.IsNullOrWhiteSpace(dto.NoiLamViec) ? null : dto.NoiLamViec.Trim(),
            CCCD = string.IsNullOrWhiteSpace(dto.CCCD) ? null : dto.CCCD.Trim(),
            NgaySinh = dto.NgaySinh.HasValue ? DateTime.SpecifyKind(dto.NgaySinh.Value, DateTimeKind.Utc) : null,
            GioiTinh = string.IsNullOrWhiteSpace(dto.GioiTinh) ? null : dto.GioiTinh.Trim(),
            TaiKhoanId = string.IsNullOrWhiteSpace(dto.TaiKhoanId) ? null : dto.TaiKhoanId.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.PhuHuynhs.Add(parent);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(parent);
    }

    public async Task<ParentDto> UpdateAsync(string id, UpdateParentDto dto, CancellationToken cancellationToken = default)
    {
        var parent = await _context.PhuHuynhs.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (parent == null)
        {
            throw new NotFoundException(nameof(PhuHuynh), id);
        }

        if (string.IsNullOrWhiteSpace(dto.HoTen))
        {
            throw new ValidationException("Họ tên phụ huynh không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(dto.SoDienThoai))
        {
            throw new ValidationException("Số điện thoại không được để trống.");
        }

        parent.HoTen = dto.HoTen.Trim();
        parent.SoDienThoai = dto.SoDienThoai.Trim();
        parent.Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim();
        parent.DiaChi = string.IsNullOrWhiteSpace(dto.DiaChi) ? null : dto.DiaChi.Trim();
        parent.MoiQuanHe = string.IsNullOrWhiteSpace(dto.MoiQuanHe) ? null : dto.MoiQuanHe.Trim();
        parent.NgheNghiep = string.IsNullOrWhiteSpace(dto.NgheNghiep) ? null : dto.NgheNghiep.Trim();
        parent.NoiLamViec = string.IsNullOrWhiteSpace(dto.NoiLamViec) ? null : dto.NoiLamViec.Trim();
        parent.CCCD = string.IsNullOrWhiteSpace(dto.CCCD) ? null : dto.CCCD.Trim();
        parent.NgaySinh = dto.NgaySinh.HasValue ? DateTime.SpecifyKind(dto.NgaySinh.Value, DateTimeKind.Utc) : null;
        parent.GioiTinh = string.IsNullOrWhiteSpace(dto.GioiTinh) ? null : dto.GioiTinh.Trim();
        parent.TaiKhoanId = string.IsNullOrWhiteSpace(dto.TaiKhoanId) ? null : dto.TaiKhoanId.Trim();
        parent.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(parent);
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var parent = await _context.PhuHuynhs.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (parent == null)
        {
            throw new NotFoundException(nameof(PhuHuynh), id);
        }

        _context.PhuHuynhs.Remove(parent);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static ParentDto MapToDto(PhuHuynh p) => new()
    {
        Id = p.Id,
        HoTen = p.HoTen,
        SoDienThoai = p.SoDienThoai,
        Email = p.Email,
        DiaChi = p.DiaChi,
        MoiQuanHe = p.MoiQuanHe,
        NgheNghiep = p.NgheNghiep,
        NoiLamViec = p.NoiLamViec,
        CCCD = p.CCCD,
        NgaySinh = p.NgaySinh,
        GioiTinh = p.GioiTinh,
        TaiKhoanId = p.TaiKhoanId,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt
    };
}
