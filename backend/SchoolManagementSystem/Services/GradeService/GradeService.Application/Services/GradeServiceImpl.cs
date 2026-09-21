using GradeService.Application.Common;
using GradeService.Application.DTOs;
using GradeService.Application.Exceptions;
using GradeService.Application.Interfaces;
using GradeService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GradeService.Application.Services;

public class GradeServiceImpl : IGradeService
{
    private readonly IGradeDbContext _context;

    public GradeServiceImpl(IGradeDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<GradeDto>> GetAllAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Khois.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(k => k.TenKhoi.ToLower().Contains(s) || k.MaKhoi.ToLower().Contains(s));
        }

        var list = await query.OrderBy(k => k.DoTuoiBatDau).ToListAsync(cancellationToken);
        return list.Select(MapToDto);
    }

    public async Task<GradeDto> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var guid = GuidHelper.ToGuid(id);
        var khoi = await _context.Khois
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == guid || k.MaKhoi.ToLower() == id.Trim().ToLower(), cancellationToken);

        if (khoi == null)
        {
            throw new NotFoundException(nameof(Khoi), id);
        }

        return MapToDto(khoi);
    }

    public async Task<GradeDto> CreateAsync(CreateGradeDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.MaKhoi))
        {
            throw new ValidationException("Mã khối không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(dto.TenKhoi))
        {
            throw new ValidationException("Tên khối không được để trống.");
        }

        if (dto.DoTuoiBatDau < 0 || dto.DoTuoiKetThuc < dto.DoTuoiBatDau)
        {
            throw new ValidationException("Độ tuổi không hợp lệ (Độ tuổi bắt đầu phải >= 0 và <= độ tuổi kết thúc).");
        }

        var guid = GuidHelper.ToGuid(dto.Id ?? dto.MaKhoi);

        var exists = await _context.Khois.AnyAsync(
            k => k.Id == guid || k.MaKhoi.ToLower() == dto.MaKhoi.Trim().ToLower(),
            cancellationToken);

        if (exists)
        {
            throw new ValidationException($"Khối học với mã '{dto.MaKhoi}' đã tồn tại trong hệ thống.");
        }

        var khoi = new Khoi
        {
            Id = guid,
            MaKhoi = dto.MaKhoi.Trim().ToUpperInvariant(),
            TenKhoi = dto.TenKhoi.Trim(),
            DoTuoiBatDau = dto.DoTuoiBatDau,
            DoTuoiKetThuc = dto.DoTuoiKetThuc,
            MoTa = dto.MoTa?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Khois.Add(khoi);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(khoi);
    }

    public async Task<GradeDto> UpdateAsync(string id, UpdateGradeDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.TenKhoi))
        {
            throw new ValidationException("Tên khối không được để trống.");
        }

        if (dto.DoTuoiBatDau < 0 || dto.DoTuoiKetThuc < dto.DoTuoiBatDau)
        {
            throw new ValidationException("Độ tuổi không hợp lệ (Độ tuổi bắt đầu phải >= 0 và <= độ tuổi kết thúc).");
        }

        var guid = GuidHelper.ToGuid(id);
        var khoi = await _context.Khois.FirstOrDefaultAsync(
            k => k.Id == guid || k.MaKhoi.ToLower() == id.Trim().ToLower(),
            cancellationToken);

        if (khoi == null)
        {
            throw new NotFoundException(nameof(Khoi), id);
        }

        khoi.TenKhoi = dto.TenKhoi.Trim();
        khoi.DoTuoiBatDau = dto.DoTuoiBatDau;
        khoi.DoTuoiKetThuc = dto.DoTuoiKetThuc;
        khoi.MoTa = dto.MoTa?.Trim();
        khoi.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(khoi);
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var guid = GuidHelper.ToGuid(id);
        var khoi = await _context.Khois.FirstOrDefaultAsync(
            k => k.Id == guid || k.MaKhoi.ToLower() == id.Trim().ToLower(),
            cancellationToken);

        if (khoi == null)
        {
            throw new NotFoundException(nameof(Khoi), id);
        }

        _context.Khois.Remove(khoi);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private static GradeDto MapToDto(Khoi k) => new()
    {
        Id = k.Id,
        MaKhoi = k.MaKhoi,
        TenKhoi = k.TenKhoi,
        DoTuoiBatDau = k.DoTuoiBatDau,
        DoTuoiKetThuc = k.DoTuoiKetThuc,
        MoTa = k.MoTa,
        CreatedAt = k.CreatedAt,
        UpdatedAt = k.UpdatedAt
    };
}