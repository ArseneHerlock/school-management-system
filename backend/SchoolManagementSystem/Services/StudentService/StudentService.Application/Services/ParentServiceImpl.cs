using Microsoft.EntityFrameworkCore;
using StudentService.Application.DTOs;
using StudentService.Application.Exceptions;
using StudentService.Application.Interfaces;
using StudentService.Domain.Entities;

namespace StudentService.Application.Services;

public class ParentServiceImpl : IParentService
{
    private readonly IStudentDbContext _context;

    public ParentServiceImpl(IStudentDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ParentDto>> GetAllAsync(string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        var query = _context.PhuHuynhs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(p => p.HoTen.ToLower().Contains(term) || p.SoDienThoai.Contains(term));
        }

        var parents = await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

        return parents.Select(MapToDto);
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
        parent.TaiKhoanId = string.IsNullOrWhiteSpace(dto.TaiKhoanId) ? null : dto.TaiKhoanId.Trim();
        parent.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(parent);
    }

    private static ParentDto MapToDto(PhuHuynh p) => new()
    {
        Id = p.Id,
        HoTen = p.HoTen,
        SoDienThoai = p.SoDienThoai,
        TaiKhoanId = p.TaiKhoanId,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt
    };
}
